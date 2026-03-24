import { useState } from 'react'
import { Modal } from './ui/Modal'
import { Button } from './ui/Button'
import { Input } from './ui/Input'
import { simulateAdvance } from '../services/api'
import { Calculator, AlertCircle, RefreshCw } from 'lucide-react'

interface AdvanceSimulationModalProps {
  isOpen: boolean
  onClose: () => void
}

export function AdvanceSimulationModal({ isOpen, onClose }: AdvanceSimulationModalProps) {
  const [amount, setAmount] = useState('')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [result, setResult] = useState<{
    gross_amount: number
    fee_amount: number
    fee_percentage: number
    net_amount: number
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
    setAmount('')
    setError('')
    setResult(null)
    onClose()
  }

  async function handleSimulate() {
    const value = parseInputCurrency(amount)
    if (isNaN(value) || value <= 0) {
      setError('Informe um valor valido.')
      return
    }

    setError('')
    setLoading(true)

    try {
      const data = await simulateAdvance(value)
      setResult({
        gross_amount: data.gross_amount,
        fee_amount: data.fee_amount,
        fee_percentage: data.fee_percentage,
        net_amount: data.net_amount,
        created_at: data.created_at,
      })
    } catch (err: unknown) {
      const axiosError = err as { response?: { data?: { detail?: string; errors?: string[] } } }
      const detail = axiosError.response?.data?.detail
        ?? axiosError.response?.data?.errors?.[0]
        ?? 'Erro ao simular antecipacao.'
      setError(detail)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      title=""
      size="sm"
    >
      <div className="space-y-5">
        <div className="flex items-center gap-3 rounded-lg border-2 border-dashed border-blue-500/50 bg-blue-500/10 p-4">
          <Calculator size={24} className="text-blue-400 shrink-0" />
          <div>
            <h3 className="text-lg font-semibold text-blue-400">Simulacao de Antecipacao</h3>
            <p className="text-xs text-gray-400 mt-0.5">
              Apenas calculo estimado. Nenhum valor sera registrado.
            </p>
          </div>
        </div>

        <Input
          label="Valor da antecipacao (R$)"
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

        <Button className="w-full" onClick={handleSimulate} loading={loading}>
          <Calculator size={16} className="mr-2" />
          {result ? 'Recalcular' : 'Calcular'}
        </Button>

        {result && (
          <div className="rounded-lg border-2 border-dashed border-blue-500/30 bg-gray-50 dark:bg-dark-bg p-4 space-y-2 text-sm">
            <div className="flex items-center gap-2 mb-3">
              <RefreshCw size={14} className="text-blue-400" />
              <span className="text-xs font-semibold text-blue-400 uppercase tracking-wide">Resultado da Simulacao</span>
            </div>

            <div className="flex justify-between">
              <span className="text-gray-500 dark:text-gray-400">Data</span>
              <span className="dark:text-white font-semibold">
                {new Date(result.created_at).toLocaleDateString('pt-BR', {
                  day: '2-digit', month: '2-digit', year: 'numeric',
                  hour: '2-digit', minute: '2-digit', second: '2-digit',
                })}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-gray-500 dark:text-gray-400">Status</span>
              <span className="text-blue-400 font-semibold">Simulacao</span>
            </div>
            <div className="flex justify-between">
              <span className="text-gray-500 dark:text-gray-400">Valor bruto</span>
              <span className="dark:text-white font-semibold">{formatCurrency(result.gross_amount)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-gray-500 dark:text-gray-400">Taxa ({result.fee_percentage}%)</span>
              <span className="text-orange-500 font-semibold">{formatCurrency(result.fee_amount)}</span>
            </div>
            <div className="flex justify-between border-t border-gray-200 dark:border-gray-700 pt-2">
              <span className="text-gray-500 dark:text-gray-400 font-semibold">Valor liquido</span>
              <span className="text-green-500 font-bold">{formatCurrency(result.net_amount)}</span>
            </div>
          </div>
        )}
      </div>
    </Modal>
  )
}
