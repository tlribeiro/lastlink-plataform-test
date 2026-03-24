import { useEffect, useState, useCallback } from 'react'
import { DataTable, type Column } from '../components/ui/DataTable'
import { Badge } from '../components/ui/Badge'
import { Modal } from '../components/ui/Modal'
import { Card } from '../components/ui/Card'
import { Button } from '../components/ui/Button'
import { Input } from '../components/ui/Input'
import { SuccessModal } from '../components/ui/SuccessModal'
import { getUsers, getUserById, getCreatorTax, addPendingBalance, type UserItem, type PagedResponse, type CreatorTax, type BalanceSummary } from '../services/api'
import { Search, User, Wallet, Percent, Plus, AlertCircle } from 'lucide-react'
import { receivablesApi } from '../services/api'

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

export function CreatorsPage() {
  // Saldo modal
  const [balanceUser, setBalanceUser] = useState<UserItem | null>(null)
  const [availableAmount, setAvailableAmount] = useState('')
  const [pendingAmount, setPendingAmount] = useState('')
  const [blockedAmount, setBlockedAmount] = useState('')
  const [balanceLoading, setBalanceLoading] = useState(false)
  const [balanceSuccess, setBalanceSuccess] = useState('')
  const [balanceError, setBalanceError] = useState('')

  function formatInputCurrency(value: string): string {
    const numbers = value.replace(/\D/g, '')
    if (!numbers) return ''
    const cents = parseInt(numbers, 10)
    return (cents / 100).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
  }

  function parseInputCurrency(formatted: string): number {
    if (!formatted) return 0
    return parseFloat(formatted.replace(/\./g, '').replace(',', '.'))
  }

  async function handleOpenBalanceModal(item: UserItem, e: React.MouseEvent) {
    e.stopPropagation()
    setBalanceUser(item)
    setAvailableAmount('')
    setPendingAmount('')
    setBlockedAmount('')
    setBalanceSuccess('')
    setBalanceError('')

    try {
      const res = await receivablesApi.get<BalanceSummary>(`/balance/${item.id}`)
      const b = res.data
      if (b.available_balance > 0) setAvailableAmount(b.available_balance.toLocaleString('pt-BR', { minimumFractionDigits: 2 }))
      if (b.pending_balance > 0) setPendingAmount(b.pending_balance.toLocaleString('pt-BR', { minimumFractionDigits: 2 }))
      if (b.blocked_balance > 0) setBlockedAmount(b.blocked_balance.toLocaleString('pt-BR', { minimumFractionDigits: 2 }))
    } catch {
      // Sem saldo ainda — inputs ficam vazios
    }
  }

  async function handleAddBalance() {
    if (!balanceUser) return
    const available = parseInputCurrency(availableAmount)
    const pending = parseInputCurrency(pendingAmount)
    const blocked = parseInputCurrency(blockedAmount)

    if (available < 0 || pending < 0 || blocked < 0) {
      setBalanceError('Os valores não podem ser negativos.')
      return
    }

    setBalanceLoading(true)
    setBalanceError('')
    try {
      await receivablesApi.post('/balance', {
        creator_id: balanceUser.id,
        creator_name: balanceUser.name,
        available_balance: available,
        pending_balance: pending,
        blocked_balance: blocked,
      })
      setBalanceSuccess(balanceUser.name)
      setBalanceUser(null)
    } catch (err: unknown) {
      const axiosError = err as { response?: { data?: { detail?: string } } }
      setBalanceError(axiosError.response?.data?.detail ?? 'Erro ao atualizar saldo.')
    } finally {
      setBalanceLoading(false)
    }
  }

  const columns: Column<UserItem>[] = [
    { key: 'name', label: 'Nome' },
    { key: 'email', label: 'E-mail' },
    {
      key: 'role', label: 'Role',
      render: (item) => <Badge variant={item.role === 'Admin' ? 'info' : 'success'}>{item.role}</Badge>,
    },
    { key: 'created_at', label: 'Criado em', render: (item) => formatDate(item.created_at) },
    { key: 'updated_at', label: 'Atualizado em', render: (item) => formatDate(item.updated_at) },
    {
      key: 'actions', label: '',
      render: (item) => (
        <div className="flex items-center gap-3">
          <span className="text-brand hover:underline text-sm">Visualizar</span>
          <button
            onClick={(e) => handleOpenBalanceModal(item, e)}
            className="flex items-center gap-1 text-yellow-500 hover:text-yellow-400 text-sm"
          >
            <Plus size={14} /> Saldo
          </button>
        </div>
      ),
    },
  ]

  const [data, setData] = useState<PagedResponse<UserItem>>({
    items: [],
    page: 1,
    page_size: 10,
    total_count: 0,
    total_pages: 0,
  })
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)
  const [search, setSearch] = useState('')
  const [loading, setLoading] = useState(true)

  // Modal
  const [selectedUser, setSelectedUser] = useState<UserItem | null>(null)
  const [tax, setTax] = useState<CreatorTax | null>(null)
  const [balance, setBalance] = useState<BalanceSummary | null>(null)
  const [modalLoading, setModalLoading] = useState(false)

  const fetchData = useCallback(async () => {
    setLoading(true)
    try {
      const result = await getUsers({
        role: 'Creator',
        name: search || undefined,
        page,
        page_size: pageSize,
      })
      setData(result)
    } catch (error) {
      console.error('Erro ao carregar creators:', error)
    } finally {
      setLoading(false)
    }
  }, [page, pageSize, search])

  useEffect(() => {
    fetchData()
  }, [fetchData])

  async function handleOpenDetail(item: UserItem) {
    setSelectedUser(item)
    setModalLoading(true)
    setTax(null)
    setBalance(null)

    try {
      const [taxResult, balanceResult] = await Promise.allSettled([
        getCreatorTax(item.id),
        receivablesApi.get<BalanceSummary>(`/balance/${item.id}`).then(r => r.data),
      ])

      if (taxResult.status === 'fulfilled') setTax(taxResult.value)
      if (balanceResult.status === 'fulfilled') setBalance(balanceResult.value)
    } catch (error) {
      console.error('Erro ao carregar detalhes:', error)
    } finally {
      setModalLoading(false)
    }
  }

  function handleCloseModal() {
    setSelectedUser(null)
    setTax(null)
    setBalance(null)
  }

  return (
    <div>
      <h2 className="mb-6 text-2xl font-bold text-gray-900 dark:text-white">
        Creators
      </h2>

      <div className="mb-4 flex items-center gap-3">
        <div className="relative w-80">
          <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" />
          <input
            type="text"
            placeholder="Buscar por nome..."
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1) }}
            className="w-full rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-dark-bg pl-10 pr-4 py-2 text-sm dark:text-gray-300 placeholder-gray-400 focus:border-brand focus:outline-none"
          />
        </div>
      </div>

      <DataTable<UserItem>
        columns={columns}
        data={data.items}
        page={data.page}
        pageSize={data.page_size}
        totalCount={data.total_count}
        totalPages={data.total_pages}
        onPageChange={setPage}
        onPageSizeChange={(size) => { setPageSize(size); setPage(1) }}
        loading={loading}
        emptyMessage="Nenhum creator encontrado."
        onRowClick={handleOpenDetail}
      />

      {/* Modal de detalhes */}
      <Modal
        isOpen={!!selectedUser}
        onClose={handleCloseModal}
        title={selectedUser?.name ?? 'Detalhes do Creator'}
        size="lg"
      >
        {modalLoading ? (
          <div className="flex items-center justify-center py-8">
            <p className="text-gray-400">Carregando detalhes...</p>
          </div>
        ) : selectedUser && (
          <div className="grid grid-cols-1 md:grid-cols-3 gap-5">
            <Card title="Dados do Usuário">
              <div className="flex items-center gap-3 mb-4">
                <User size={36} className="text-brand" />
                <div>
                  <p className="font-semibold dark:text-white">{selectedUser.name}</p>
                  <p className="text-sm text-gray-500 dark:text-gray-400">{selectedUser.email}</p>
                </div>
              </div>
              <div className="space-y-2 text-sm">
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">Role</span>
                  <Badge variant="success">{selectedUser.role}</Badge>
                </div>
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">ID</span>
                  <span className="dark:text-gray-300 font-mono text-xs">{selectedUser.id.slice(0, 8)}...</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">Criado em</span>
                  <span className="dark:text-gray-300">{formatDate(selectedUser.created_at)}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">Atualizado em</span>
                  <span className="dark:text-gray-300">{formatDate(selectedUser.updated_at)}</span>
                </div>
              </div>
            </Card>

            <Card title="Saldo">
              <div className="flex items-center gap-2 mb-4">
                <Wallet size={20} className="text-green-500" />
                <span className="text-sm text-gray-500 dark:text-gray-400">Resumo financeiro</span>
              </div>
              <div className="space-y-2 text-sm">
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">Disponível</span>
                  <span className="font-semibold text-green-500">{formatCurrency(balance?.available_balance ?? 0)}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">Pendente</span>
                  <span className="font-semibold text-yellow-500">{formatCurrency(balance?.pending_balance ?? 0)}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">Bloqueado</span>
                  <span className="font-semibold text-red-500">{formatCurrency(balance?.blocked_balance ?? 0)}</span>
                </div>
                <div className="flex justify-between border-t border-gray-200 dark:border-gray-700 pt-2">
                  <span className="text-gray-500 dark:text-gray-400 font-semibold">Total</span>
                  <span className="dark:text-white font-bold">{formatCurrency(balance?.total_balance ?? 0)}</span>
                </div>
              </div>
            </Card>

            <Card title="Taxas">
              <div className="flex items-center gap-2 mb-4">
                <Percent size={20} className="text-orange-500" />
                <span className="text-sm text-gray-500 dark:text-gray-400">Taxas aplicadas</span>
              </div>
              <div className="space-y-2 text-sm">
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">Antecipação</span>
                  <span className="dark:text-white font-semibold">{tax?.advance_fee_percentage ?? 5.00}%</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-gray-500 dark:text-gray-400">Venda</span>
                  <span className="dark:text-white font-semibold">{tax?.sale_fee_percentage ?? 6.99}%</span>
                </div>
              </div>
              {!tax && (
                <p className="text-xs text-gray-400 mt-3 italic">Taxas padrão do sistema — sem taxa personalizada.</p>
              )}
            </Card>
          </div>
        )}
      </Modal>

      {/* Modal adicionar saldo */}
      <Modal
        isOpen={!!balanceUser}
        onClose={() => setBalanceUser(null)}
        title="Adicionar Saldo"
        size="sm"
      >
        <div className="space-y-4">
          <div className="flex items-center gap-3 mb-2">
            <User size={36} className="text-brand" />
            <div>
              <p className="font-semibold dark:text-white">{balanceUser?.name}</p>
              <p className="text-sm text-gray-500 dark:text-gray-400">{balanceUser?.email}</p>
            </div>
          </div>

          <p className="text-xs text-gray-400">
            Os valores informados substituirão o saldo atual do creator.
          </p>

          <Input
            label="Saldo Disponível (R$)"
            type="text"
            inputMode="numeric"
            placeholder="0,00"
            value={availableAmount}
            onChange={(e) => { setAvailableAmount(formatInputCurrency(e.target.value)); setBalanceError('') }}
          />

          <Input
            label="Saldo Pendente (R$)"
            type="text"
            inputMode="numeric"
            placeholder="0,00"
            value={pendingAmount}
            onChange={(e) => { setPendingAmount(formatInputCurrency(e.target.value)); setBalanceError('') }}
          />

          <Input
            label="Saldo Bloqueado (R$)"
            type="text"
            inputMode="numeric"
            placeholder="0,00"
            value={blockedAmount}
            onChange={(e) => { setBlockedAmount(formatInputCurrency(e.target.value)); setBalanceError('') }}
          />

          {balanceError && (
            <div className="flex items-center gap-2 text-sm text-red-400">
              <AlertCircle size={16} />
              <span>{balanceError}</span>
            </div>
          )}

          <Button className="w-full" onClick={handleAddBalance} loading={balanceLoading}>
            Salvar Saldo
          </Button>
        </div>
      </Modal>

      <SuccessModal
        isOpen={!!balanceSuccess}
        onClose={() => setBalanceSuccess('')}
        title="Saldo atualizado!"
        message={`O saldo de ${balanceSuccess} foi atualizado com sucesso.`}
      />
    </div>
  )
}
