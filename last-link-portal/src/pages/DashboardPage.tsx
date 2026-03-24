import { useEffect, useState, useCallback } from 'react'
import { Card } from '../components/ui/Card'
import { Button } from '../components/ui/Button'
import { AdvanceRequestModal } from '../components/AdvanceRequestModal'
import { Wallet, Clock, ArrowUpDown, TrendingUp, Users, Shield, UserCircle, Lock, Plus } from 'lucide-react'
import useAuth from '../hooks/useAuth'
import { getBalanceSummary, getAdvanceSummary, getUsersSummary, type BalanceSummary, type AdvanceSummary, type UsersSummary } from '../services/api'

function formatCurrency(value: number): string {
  return value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
}

export function DashboardPage() {
  const { user } = useAuth()
  const isAdmin = user?.role === 'Admin'

  const [balanceSummary, setBalanceSummary] = useState<BalanceSummary | null>(null)
  const [advanceSummary, setAdvanceSummary] = useState<AdvanceSummary | null>(null)
  const [usersSummary, setUsersSummary] = useState<UsersSummary | null>(null)
  const [loading, setLoading] = useState(true)
  const [showAdvanceModal, setShowAdvanceModal] = useState(false)

  const fetchData = useCallback(async () => {
    setLoading(true)
    try {
      const promises: Promise<unknown>[] = [
        getBalanceSummary(),
        getAdvanceSummary(),
      ]

      if (isAdmin) {
        promises.push(getUsersSummary())
      }

      const results = await Promise.all(promises)
      setBalanceSummary(results[0] as BalanceSummary)
      setAdvanceSummary(results[1] as AdvanceSummary)

      if (isAdmin && results[2]) {
        setUsersSummary(results[2] as UsersSummary)
      }
    } catch (error) {
      console.error('Erro ao carregar dashboard:', error)
    } finally {
      setLoading(false)
    }
  }, [isAdmin])

  useEffect(() => {
    fetchData()
  }, [fetchData])

  const financialCards = [
    {
      title: 'Saldo Disponível',
      value: formatCurrency(balanceSummary?.available_balance ?? 0),
      icon: Wallet,
      color: 'text-green-500',
    },
    {
      title: 'Saldo Pendente',
      value: formatCurrency(balanceSummary?.pending_balance ?? 0),
      icon: Clock,
      color: 'text-yellow-500',
    },
    {
      title: 'Saldo Bloqueado',
      value: formatCurrency(balanceSummary?.blocked_balance ?? 0),
      icon: Lock,
      color: 'text-red-500',
    },
    {
      title: 'Antecipações Pendentes',
      value: String(advanceSummary?.pending_count ?? 0),
      icon: ArrowUpDown,
      color: 'text-blue-500',
    },
    {
      title: 'Total Antecipado',
      value: formatCurrency(advanceSummary?.total_net_amount ?? 0),
      icon: TrendingUp,
      color: 'text-purple-500',
    },
    {
      title: 'Taxas Acumuladas',
      value: formatCurrency(advanceSummary?.total_fee_amount ?? 0),
      icon: TrendingUp,
      color: 'text-orange-500',
    },
  ]

  const platformCards = [
    { title: 'Total de Usuários', value: String(usersSummary?.total_users ?? 0), icon: Users, color: 'text-brand' },
    { title: 'Creators', value: String(usersSummary?.total_creators ?? 0), icon: UserCircle, color: 'text-green-500' },
    { title: 'Administradores', value: String(usersSummary?.total_admins ?? 0), icon: Shield, color: 'text-blue-500' },
  ]

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <p className="text-gray-400">Carregando...</p>
      </div>
    )
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold dark:text-white">
          Olá, {user?.name}!
        </h1>
        {!isAdmin && (
          <Button onClick={() => setShowAdvanceModal(true)}>
            <Plus size={16} className="mr-2" />
            Solicitar Antecipação
          </Button>
        )}
      </div>

      <h2 className="text-lg font-semibold mb-4 dark:text-gray-300">
        {isAdmin ? 'Visão Geral - Recebíveis' : 'Meu Resumo Financeiro'}
      </h2>
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
        {financialCards.map((card) => (
          <Card key={card.title}>
            <div className="flex items-center justify-between">
              <div>
                <p className="text-sm text-gray-500 dark:text-gray-400">{card.title}</p>
                <p className="text-2xl font-bold mt-1 dark:text-white">{card.value}</p>
              </div>
              <card.icon size={32} className={card.color} />
            </div>
          </Card>
        ))}
      </div>

      {isAdmin && (
        <>
          <h2 className="text-lg font-semibold mt-8 mb-4 dark:text-gray-300">
            Usuários
          </h2>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
            {platformCards.map((card) => (
              <Card key={card.title}>
                <div className="flex items-center justify-between">
                  <div>
                    <p className="text-sm text-gray-500 dark:text-gray-400">{card.title}</p>
                    <p className="text-2xl font-bold mt-1 dark:text-white">{card.value}</p>
                  </div>
                  <card.icon size={32} className={card.color} />
                </div>
              </Card>
            ))}
          </div>
        </>
      )}

      <AdvanceRequestModal
        isOpen={showAdvanceModal}
        onClose={() => setShowAdvanceModal(false)}
        onSuccess={fetchData}
      />
    </div>
  )
}
