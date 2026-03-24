import { useState } from 'react'
import { Modal } from './ui/Modal'
import { Button } from './ui/Button'
import { Input } from './ui/Input'
import { createAdvance } from '../services/api'
import useAuth from '../hooks/useAuth'
import { CheckCircle, AlertCircle } from 'lucide-react'

interface AdvanceRequestModalProps {
  isOpen: boolean
  onClose: () => void
  onSuccess?: () => void
}

export function AdvanceRequestModal({ isOpen, onClose, onSuccess }: AdvanceRequestModalProps) {
  const { user } = useAuth()
  const [amount, setAmount] = useState('')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState<{
    gross_amount: number
    fee_amount: number
    fee_percentage: number
    net_amount: number
    status: string
    created_at: string
  } | null>(null)

  function formatCurrency(value: number): string {
    return value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
  }

  function formatInputCurrency(value: string): string {
    const numbers = value.replace(/\D/g, '')
    if (!numbers) return ''
    const cents = parseInt(numbers, 10)
    return (cents / 100).toLocaleString('pt-BR', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    })
  }

  function parseInputCurrency(formatted: string): number {
    if (!formatted) return 0
    return parseFloat(formatted.replace(/\./g, '').replace(',', '.'))
  }

  function handleAmountChange(e: React.ChangeEvent<HTMLInputElement>) {
    const formatted = formatInputCurrency(e.target.value)
    setAmount(formatted)
    setError('')
  }

  function handleClose() {
    const hadSuccess = !!success
    setAmount('')
    setError('')
    setSuccess(null)
    onClose()
    if (hadSuccess) onSuccess?.()
  }

  async function handleSubmit() {
    if (!user?.id) return

    const value = parseInputCurrency(amount)
    if (isNaN(value) || value <= 0) {
      setError('Informe um valor válido.')
      return
    }

    setError('')
    setLoading(true)

    try {
      const result = await createAdvance(user.id, value)
      setSuccess({
        gross_amount: result.gross_amount,
        fee_amount: result.fee_amount,
        fee_percentage: result.fee_percentage,
        net_amount: result.net_amount,
        status: result.status,
        created_at: result.created_at,
      })
    } catch (err: unknown) {
      const axiosError = err as { response?: { data?: { detail?: string; errors?: string[] } } }
      const detail = axiosError.response?.data?.detail
        ?? axiosError.response?.data?.errors?.[0]
        ?? 'Erro ao solicitar antecipação.'
      setError(detail)
    } finally {
      setLoading(false)
    }
  }

  const statusLabel: Record<string, string> = {
    Pending: 'Pendente',
    Approved: 'Aprovada',
    Rejected: 'Recusada',
    Cancelled: 'Cancelada',
  }

  return (
    <>
      <Modal
        isOpen={isOpen && !success}
        onClose={handleClose}
        title="Solicitar Antecipação"
        size="sm"
      >
        <div className="space-y-5">
          <p className="text-sm text-gray-500 dark:text-gray-400">
            Informe o valor que deseja antecipar. O valor mínimo é R$ 100,00.
          </p>

          <Input
            label="Valor da antecipação (R$)"
            type="text"
            inputMode="numeric"
            placeholder="0,00"
            value={amount}
            onChange={handleAmountChange}
          />

          {error && (
            <div className="flex items-center gap-2 text-sm text-red-400">
              <AlertCircle size={16} />
              <span>{error}</span>
            </div>
          )}

          <Button className="w-full" onClick={handleSubmit} loading={loading}>
            Solicitar Antecipação
          </Button>
        </div>
      </Modal>

      <Modal
        isOpen={isOpen && !!success}
        onClose={handleClose}
        size="sm"
      >
        {success && (
          <div className="text-center py-4">
            <CheckCircle size={48} className="text-green-500 mx-auto mb-4" />
            <h3 className="text-lg font-semibold dark:text-white mb-4">Solicitação enviada!</h3>
            <div className="space-y-2 text-sm text-left bg-gray-50 dark:bg-dark-bg rounded-lg p-4">
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Data</span>
                <span className="dark:text-white font-semibold">{new Date(success.created_at).toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', second: '2-digit' })}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Status</span>
                <span className="text-yellow-500 font-semibold">{statusLabel[success.status] ?? success.status}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Valor bruto</span>
                <span className="dark:text-white font-semibold">{formatCurrency(success.gross_amount)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Taxa ({success.fee_percentage}%)</span>
                <span className="text-orange-500 font-semibold">{formatCurrency(success.fee_amount)}</span>
              </div>
              <div className="flex justify-between border-t border-gray-200 dark:border-gray-700 pt-2">
                <span className="text-gray-500 dark:text-gray-400 font-semibold">Valor líquido</span>
                <span className="text-green-500 font-bold">{formatCurrency(success.net_amount)}</span>
              </div>
            </div>
            <p className="text-xs text-gray-400 mt-4">A solicitação está pendente de aprovação.</p>
            <Button className="mt-4 w-full" onClick={handleClose}>Fechar</Button>
          </div>
        )}
      </Modal>
    </>
  )
}
