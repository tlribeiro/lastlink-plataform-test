import { useEffect, useState, useCallback } from 'react'
import { Card } from '../components/ui/Card'
import { DataTable, type Column } from '../components/ui/DataTable'
import { Badge } from '../components/ui/Badge'
import useAuth from '../hooks/useAuth'
import {
  getBalanceSummary, getTransactions,
  type BalanceSummary, type TransactionItem, type PagedResponse
} from '../services/api'
import { Wallet, Clock, Lock, ArrowDownCircle, ArrowUpCircle, Filter } from 'lucide-react'

function formatCurrency(value: number): string {
  return value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
}

function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString('pt-BR', {
    day: '2-digit', month: '2-digit', year: 'numeric',
    hour: '2-digit', minute: '2-digit', second: '2-digit',
  })
}

const typeLabel: Record<string, string> = {
  Sale: 'Venda',
  Release: 'Liberacao',
  Advance: 'Antecipacao',
  Withdrawal: 'Saque',
  Chargeback: 'Estorno',
  ChargebackReversal: 'Reversao Estorno',
  Fee: 'Taxa',
}

const typeVariant: Record<string, 'success' | 'warning' | 'danger' | 'info'> = {
  Sale: 'success',
  Release: 'success',
  Advance: 'info',
  Withdrawal: 'warning',
  Chargeback: 'danger',
  ChargebackReversal: 'success',
  Fee: 'danger',
}

const creditTypes = ['Sale', 'Release', 'Advance', 'ChargebackReversal']

export function BalancePage() {
  const { user } = useAuth()
  const [balance, setBalance] = useState<BalanceSummary | null>(null)
  const [transactions, setTransactions] = useState<PagedResponse<TransactionItem>>({
    items: [], page: 1, page_size: 10, total_count: 0, total_pages: 0,
  })
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)
  const [typeFilter, setTypeFilter] = useState('')
  const [loading, setLoading] = useState(true)

  const columns: Column<TransactionItem>[] = [
    {
      key: 'created_at', label: 'Data',
      render: (item) => formatDate(item.created_at),
    },
    {
      key: 'type', label: 'Tipo',
      render: (item) => (
        <Badge variant={typeVariant[item.type] ?? 'info'}>
          {typeLabel[item.type] ?? item.type}
        </Badge>
      ),
    },
    {
      key: 'description', label: 'Descricao',
      render: (item) => item.description.replace(/[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}/gi, '').replace(/#/g, '').replace(/\s+/g, ' ').replace(/\s+-/g, ' -').trim(),
    },
    {
      key: 'amount', label: 'Valor',
      render: (item) => {
        const isCredit = creditTypes.includes(item.type)
        return (
          <div className="flex items-center gap-1">
            {isCredit
              ? <ArrowDownCircle size={14} className="text-green-500" />
              : <ArrowUpCircle size={14} className="text-red-500" />
            }
            <span className={isCredit ? 'text-green-500 font-semibold' : 'text-red-500 font-semibold'}>
              {isCredit ? '+' : '-'} {formatCurrency(item.amount)}
            </span>
          </div>
        )
      },
    },
  ]

  const fetchData = useCallback(async () => {
    if (!user?.id) return
    setLoading(true)
    try {
      const [balanceData, txData] = await Promise.all([
        getBalanceSummary(),
        getTransactions(user.id, {
          type: typeFilter || undefined,
          page,
          page_size: pageSize,
          sort_direction: 'desc',
        }),
      ])
      setBalance(balanceData)
      setTransactions(txData)
    } catch (error) {
      console.error('Erro ao carregar extrato:', error)
    } finally {
      setLoading(false)
    }
  }, [user?.id, page, pageSize, typeFilter])

  useEffect(() => {
    fetchData()
  }, [fetchData])

  return (
    <div>
      <h2 className="mb-6 text-2xl font-bold text-gray-900 dark:text-white">
        Extrato da Conta
      </h2>

      {/* Resumo do saldo */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mb-6">
        <Card>
          <div className="flex items-center justify-between">
            <div>
              <p className="text-sm text-gray-500 dark:text-gray-400">Disponivel</p>
              <p className="text-2xl font-bold text-green-500">{formatCurrency(balance?.available_balance ?? 0)}</p>
            </div>
            <Wallet size={28} className="text-green-500" />
          </div>
        </Card>
        <Card>
          <div className="flex items-center justify-between">
            <div>
              <p className="text-sm text-gray-500 dark:text-gray-400">Pendente</p>
              <p className="text-2xl font-bold text-yellow-500">{formatCurrency(balance?.pending_balance ?? 0)}</p>
            </div>
            <Clock size={28} className="text-yellow-500" />
          </div>
        </Card>
        <Card>
          <div className="flex items-center justify-between">
            <div>
              <p className="text-sm text-gray-500 dark:text-gray-400">Bloqueado</p>
              <p className="text-2xl font-bold text-red-500">{formatCurrency(balance?.blocked_balance ?? 0)}</p>
            </div>
            <Lock size={28} className="text-red-500" />
          </div>
        </Card>
      </div>

      <div className="mb-4 flex items-center gap-3">
        <Filter size={16} className="text-gray-400" />
        <select
          value={typeFilter}
          onChange={(e) => { setTypeFilter(e.target.value); setPage(1) }}
          className="rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-dark-bg px-3 py-2 text-sm dark:text-gray-300 focus:border-brand focus:outline-none"
        >
          <option value="">Todos os tipos</option>
          <option value="Advance">Antecipacao</option>
          <option value="Fee">Taxa</option>
          <option value="Sale">Venda</option>
          <option value="Release">Liberacao</option>
          <option value="Withdrawal">Saque</option>
          <option value="Chargeback">Estorno</option>
        </select>
      </div>

      <DataTable<TransactionItem>
        columns={columns}
        data={transactions.items}
        page={transactions.page}
        pageSize={transactions.page_size}
        totalCount={transactions.total_count}
        totalPages={transactions.total_pages}
        onPageChange={setPage}
        onPageSizeChange={(size) => { setPageSize(size); setPage(1) }}
        loading={loading}
        emptyMessage="Nenhuma transacao encontrada."
      />
    </div>
  )
}
