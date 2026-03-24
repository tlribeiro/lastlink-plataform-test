import { useEffect, useState } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import { Card } from '../components/ui/Card'
import { Button } from '../components/ui/Button'
import { Badge } from '../components/ui/Badge'
import { getUserById, getCreatorTax, getBalanceSummary, type UserItem, type CreatorTax, type BalanceSummary } from '../services/api'
import { ArrowLeft, User, Wallet, Percent } from 'lucide-react'

function formatDate(dateStr: string | null): string {
  if (!dateStr) return '—'
  return new Date(dateStr).toLocaleDateString('pt-BR', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

function formatCurrency(value: number): string {
  return value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
}

export function CreatorDetailPage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const [user, setUser] = useState<UserItem | null>(null)
  const [tax, setTax] = useState<CreatorTax | null>(null)
  const [balance, setBalance] = useState<BalanceSummary | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    async function fetchData() {
      if (!id) return

      try {
        const userData = await getUserById(id)
        setUser(userData)

        const [taxData, balanceData] = await Promise.allSettled([
          getCreatorTax(id),
          getBalanceSummary(),
        ])

        if (taxData.status === 'fulfilled') setTax(taxData.value)
        if (balanceData.status === 'fulfilled') setBalance(balanceData.value)
      } catch (error) {
        console.error('Erro ao carregar creator:', error)
      } finally {
        setLoading(false)
      }
    }

    fetchData()
  }, [id])

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <p className="text-gray-400">Carregando...</p>
      </div>
    )
  }

  if (!user) {
    return (
      <div className="flex items-center justify-center h-64">
        <p className="text-gray-400">Creator não encontrado.</p>
      </div>
    )
  }

  return (
    <div>
      <div className="mb-6 flex items-center gap-4">
        <Button variant="ghost" onClick={() => navigate('/creators')}>
          <ArrowLeft size={18} />
        </Button>
        <h2 className="text-2xl font-bold text-gray-900 dark:text-white">
          {user.name}
        </h2>
        <Badge variant={user.role === 'Admin' ? 'info' : 'success'}>
          {user.role}
        </Badge>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <Card title="Dados do Usuário">
          <div className="flex items-center gap-3 mb-4">
            <User size={40} className="text-brand" />
            <div>
              <p className="text-lg font-semibold dark:text-white">{user.name}</p>
              <p className="text-sm text-gray-500 dark:text-gray-400">{user.email}</p>
            </div>
          </div>
          <div className="space-y-2 text-sm">
            <div className="flex justify-between">
              <span className="text-gray-500 dark:text-gray-400">ID</span>
              <span className="dark:text-gray-300 font-mono text-xs">{user.id}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-gray-500 dark:text-gray-400">Criado em</span>
              <span className="dark:text-gray-300">{formatDate(user.created_at)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-gray-500 dark:text-gray-400">Atualizado em</span>
              <span className="dark:text-gray-300">{formatDate(user.updated_at)}</span>
            </div>
          </div>
        </Card>

        <Card title="Saldo">
          <div className="flex items-center gap-2 mb-4">
            <Wallet size={24} className="text-green-500" />
            <span className="text-sm text-gray-500 dark:text-gray-400">Resumo financeiro</span>
          </div>
          {balance ? (
            <div className="space-y-3 text-sm">
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Disponível</span>
                <span className="dark:text-white font-semibold text-green-500">
                  {formatCurrency(balance.available_balance)}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Pendente</span>
                <span className="dark:text-white font-semibold text-yellow-500">
                  {formatCurrency(balance.pending_balance)}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Bloqueado</span>
                <span className="dark:text-white font-semibold text-red-500">
                  {formatCurrency(balance.blocked_balance)}
                </span>
              </div>
              <div className="flex justify-between border-t border-gray-200 dark:border-gray-700 pt-2">
                <span className="text-gray-500 dark:text-gray-400 font-semibold">Total</span>
                <span className="dark:text-white font-bold">
                  {formatCurrency(balance.total_balance)}
                </span>
              </div>
            </div>
          ) : (
            <p className="text-sm text-gray-400">Saldo não disponível.</p>
          )}
        </Card>

        <Card title="Taxas">
          <div className="flex items-center gap-2 mb-4">
            <Percent size={24} className="text-orange-500" />
            <span className="text-sm text-gray-500 dark:text-gray-400">Taxas aplicadas</span>
          </div>
          {tax ? (
            <div className="space-y-3 text-sm">
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Taxa de antecipação</span>
                <span className="dark:text-white font-semibold">{tax.advance_fee_percentage}%</span>
              </div>
              <div className="flex justify-between">
                <span className="text-gray-500 dark:text-gray-400">Taxa de venda</span>
                <span className="dark:text-white font-semibold">{tax.sale_fee_percentage}%</span>
              </div>
            </div>
          ) : (
            <p className="text-sm text-gray-400">Taxas não disponíveis.</p>
          )}
        </Card>
      </div>
    </div>
  )
}
