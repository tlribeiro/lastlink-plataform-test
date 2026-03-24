import { useEffect, useState, useCallback } from 'react'
import { DataTable, type Column } from '../components/ui/DataTable'
import { Badge } from '../components/ui/Badge'
import { Modal } from '../components/ui/Modal'
import { Button } from '../components/ui/Button'
import { Input } from '../components/ui/Input'
import { SuccessModal } from '../components/ui/SuccessModal'
import { AdvanceRequestModal } from '../components/AdvanceRequestModal'
import { AdvanceSimulationModal } from '../components/AdvanceSimulationModal'
import { getAdvances, getAdvanceHistories, getAdvanceSummary, approveAdvance, rejectAdvance, cancelAdvance, type AdvanceItem, type AdvanceSummary, type PagedResponse } from '../services/api'
import useAuth from '../hooks/useAuth'
import { Filter, Plus, Calculator, AlertTriangle, AlertCircle } from 'lucide-react'

function formatDate(dateStr: string | null): string {
  if (!dateStr) return '—'
  return new Date(dateStr).toLocaleDateString('pt-BR', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  })
}

function formatCurrency(value: number): string {
  return value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
}

const statusVariant: Record<string, 'success' | 'warning' | 'danger' | 'info'> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'danger',
  Received: 'info',
}

const statusLabel: Record<string, string> = {
  Pending: 'Pendente',
  Approved: 'Aprovada',
  Rejected: 'Recusada',
  Cancelled: 'Cancelada',
  Received: 'Recebida',
}

interface HistoryItem {
  id: string
  action: string
  user_id: string
  user_type: string
  note: string | null
  created_at: string
}

export function AdvancesPage() {
  const { user } = useAuth()
  const isAdmin = user?.role === 'Admin'

  const [data, setData] = useState<PagedResponse<AdvanceItem>>({
    items: [], page: 1, page_size: 10, total_count: 0, total_pages: 0,
  })
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)
  const [statusFilter, setStatusFilter] = useState('')
  const [loading, setLoading] = useState(true)
  const [summary, setSummary] = useState<AdvanceSummary | null>(null)

  // Modais
  const [showAdvanceModal, setShowAdvanceModal] = useState(false)
  const [showSimulationModal, setShowSimulationModal] = useState(false)
  const [selectedAdvance, setSelectedAdvance] = useState<AdvanceItem | null>(null)
  const [histories, setHistories] = useState<HistoryItem[]>([])
  const [modalLoading, setModalLoading] = useState(false)

  // Aprovar/Recusar
  const [showApproveConfirm, setShowApproveConfirm] = useState(false)
  const [showRejectModal, setShowRejectModal] = useState(false)
  const [rejectReason, setRejectReason] = useState('')
  const [actionLoading, setActionLoading] = useState(false)
  const [actionError, setActionError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [showCancelModal, setShowCancelModal] = useState(false)
  const [cancelReason, setCancelReason] = useState('')

  const columns: Column<AdvanceItem>[] = [
    ...(isAdmin ? [{
      key: 'creator_name',
      label: 'Creator',
      render: (item: AdvanceItem) => item.creator_name ?? '—',
    }] : []),
    {
      key: 'gross_amount',
      label: 'Valor Bruto',
      render: (item: AdvanceItem) => formatCurrency(item.gross_amount),
    },
    {
      key: 'fee_amount',
      label: 'Taxa',
      render: (item: AdvanceItem) => `${formatCurrency(item.fee_amount)} (${item.fee_percentage}%)`,
    },
    {
      key: 'net_amount',
      label: 'Valor Líquido',
      render: (item: AdvanceItem) => formatCurrency(item.net_amount),
    },
    {
      key: 'status',
      label: 'Status',
      render: (item: AdvanceItem) => (
        <Badge variant={statusVariant[item.status] ?? 'info'}>
          {statusLabel[item.status] ?? item.status}
        </Badge>
      ),
    },
    {
      key: 'created_at',
      label: 'Solicitado em',
      render: (item: AdvanceItem) => formatDate(item.created_at),
    },
    {
      key: 'released_at',
      label: 'Liberado em',
      render: (item: AdvanceItem) => formatDate(item.released_at),
    },
    {
      key: 'actions',
      label: '',
      render: () => (
        <span className="text-brand hover:underline text-sm">Detalhes</span>
      ),
    },
  ]

  const fetchData = useCallback(async () => {
    setLoading(true)
    try {
      const result = await getAdvances({
        status: statusFilter || undefined,
        page,
        page_size: pageSize,
        sort_by: 'created_at',
        sort_direction: 'desc',
      })
      setData(result)

      const summaryResult = await getAdvanceSummary()
      setSummary(summaryResult)
    } catch (error) {
      console.error('Erro ao carregar antecipações:', error)
    } finally {
      setLoading(false)
    }
  }, [page, pageSize, statusFilter])

  useEffect(() => {
    fetchData()
  }, [fetchData])

  async function handleApprove() {
    if (!selectedAdvance) return
    setActionLoading(true)
    setActionError('')
    try {
      await approveAdvance(selectedAdvance.id)
      setShowApproveConfirm(false)
      setSelectedAdvance(null)
      setSuccessMessage('Antecipação aprovada com sucesso!')
      fetchData()
    } catch (err: unknown) {
      const axiosError = err as { response?: { data?: { detail?: string } } }
      setActionError(axiosError.response?.data?.detail ?? 'Erro ao aprovar.')
    } finally {
      setActionLoading(false)
    }
  }

  async function handleReject() {
    if (!selectedAdvance || !rejectReason) {
      setActionError('Selecione o motivo da recusa.')
      return
    }
    setActionLoading(true)
    setActionError('')
    try {
      await rejectAdvance(selectedAdvance.id, rejectReason)
      setShowRejectModal(false)
      setSelectedAdvance(null)
      setRejectReason('')
      setSuccessMessage('Antecipação recusada.')
      fetchData()
    } catch (err: unknown) {
      const axiosError = err as { response?: { data?: { detail?: string } } }
      setActionError(axiosError.response?.data?.detail ?? 'Erro ao recusar.')
    } finally {
      setActionLoading(false)
    }
  }

  async function handleCancel() {
    if (!selectedAdvance || !cancelReason.trim()) {
      setActionError('Informe o motivo do cancelamento.')
      return
    }
    setActionLoading(true)
    setActionError('')
    try {
      await cancelAdvance(selectedAdvance.id, cancelReason)
      setShowCancelModal(false)
      setSelectedAdvance(null)
      setCancelReason('')
      setSuccessMessage('Antecipação cancelada.')
      fetchData()
    } catch (err: unknown) {
      const axiosError = err as { response?: { data?: { detail?: string } } }
      setActionError(axiosError.response?.data?.detail ?? 'Erro ao cancelar.')
    } finally {
      setActionLoading(false)
    }
  }

  async function handleOpenDetail(item: AdvanceItem) {
    setSelectedAdvance(item)
    setModalLoading(true)
    try {
      const hist = await getAdvanceHistories(item.id)
      setHistories(hist)
    } catch {
      setHistories([])
    } finally {
      setModalLoading(false)
    }
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h2 className="text-2xl font-bold text-gray-900 dark:text-white">
          Antecipações
        </h2>
        {!isAdmin && (
          <div className="flex gap-3">
            <Button variant="ghost" onClick={() => setShowSimulationModal(true)}>
              <Calculator size={16} className="mr-2" />
              Simular
            </Button>
            <Button onClick={() => setShowAdvanceModal(true)}>
              <Plus size={16} className="mr-2" />
              Nova Antecipação
            </Button>
          </div>
        )}
      </div>

      {/* Totalizadores */}
      {summary && (
        <div className="flex justify-center mb-6">
          <div className="grid grid-cols-2 md:grid-cols-5 gap-2 w-[70%]">
            {[
              { label: 'Total', value: summary.total_count, color: 'border-gray-500 text-gray-300' },
              { label: 'Pendentes', value: summary.pending_count, color: 'border-yellow-500 text-yellow-500' },
              { label: 'Aprovadas', value: summary.approved_count, color: 'border-green-500 text-green-500' },
              { label: 'Recusadas', value: summary.rejected_count, color: 'border-red-500 text-red-500' },
              { label: 'Canceladas', value: summary.cancelled_count, color: 'border-orange-500 text-orange-500' },
            ].map((item) => (
              <div
                key={item.label}
                className={`rounded-lg border-l-4 bg-gray-50 dark:bg-dark-card px-4 py-4 text-center ${item.color}`}
              >
                <p className="text-sm text-gray-500 dark:text-gray-400">{item.label}</p>
                <p className="text-2xl font-bold mt-1">{item.value}</p>
              </div>
            ))}
          </div>
        </div>
      )}

      <div className="mb-4 flex items-center gap-3">
        <div className="flex items-center gap-2">
          <Filter size={16} className="text-gray-400" />
          <select
            value={statusFilter}
            onChange={(e) => { setStatusFilter(e.target.value); setPage(1) }}
            className="rounded-lg border border-gray-300 dark:border-gray-600 bg-white dark:bg-dark-bg px-3 py-2 text-sm dark:text-gray-300 focus:border-brand focus:outline-none"
          >
            <option value="">Todos os status</option>
            <option value="Pending">Pendente</option>
            <option value="Approved">Aprovada</option>
            <option value="Rejected">Recusada</option>
            <option value="Cancelled">Cancelada</option>
          </select>
        </div>
      </div>

      <DataTable<AdvanceItem>
        columns={columns}
        data={data.items}
        page={data.page}
        pageSize={data.page_size}
        totalCount={data.total_count}
        totalPages={data.total_pages}
        onPageChange={setPage}
        onPageSizeChange={(size) => { setPageSize(size); setPage(1) }}
        loading={loading}
        emptyMessage="Nenhuma antecipação encontrada."
        onRowClick={handleOpenDetail}
      />

      {/* Modal de detalhes */}
      <Modal
        isOpen={!!selectedAdvance}
        onClose={() => setSelectedAdvance(null)}
        title="Detalhes da Antecipação"
        size="lg"
      >
        {selectedAdvance && (
          <div className="space-y-6">
            <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
              <div>
                <p className="text-xs text-gray-500 dark:text-gray-400">Valor Bruto</p>
                <p className="text-lg font-bold dark:text-white">{formatCurrency(selectedAdvance.gross_amount)}</p>
              </div>
              <div>
                <p className="text-xs text-gray-500 dark:text-gray-400">Taxa ({selectedAdvance.fee_percentage}%)</p>
                <p className="text-lg font-bold text-orange-500">{formatCurrency(selectedAdvance.fee_amount)}</p>
              </div>
              <div>
                <p className="text-xs text-gray-500 dark:text-gray-400">Valor Líquido</p>
                <p className="text-lg font-bold text-green-500">{formatCurrency(selectedAdvance.net_amount)}</p>
              </div>
              <div>
                <p className="text-xs text-gray-500 dark:text-gray-400">Status</p>
                <Badge variant={statusVariant[selectedAdvance.status] ?? 'info'}>
                  {statusLabel[selectedAdvance.status] ?? selectedAdvance.status}
                </Badge>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-4 text-sm">
              {selectedAdvance.creator_name && (
                <div>
                  <span className="text-gray-500 dark:text-gray-400">Creator: </span>
                  <span className="dark:text-white">{selectedAdvance.creator_name}</span>
                </div>
              )}
              <div>
                <span className="text-gray-500 dark:text-gray-400">Solicitado em: </span>
                <span className="dark:text-white">{formatDate(selectedAdvance.created_at)}</span>
              </div>
              {selectedAdvance.released_at && (
                <div>
                  <span className="text-gray-500 dark:text-gray-400">Liberado em: </span>
                  <span className="dark:text-white">{formatDate(selectedAdvance.released_at)}</span>
                </div>
              )}
              {selectedAdvance.rejection_reason && (
                <div className="col-span-2">
                  <span className="text-gray-500 dark:text-gray-400">Motivo da recusa: </span>
                  <span className="text-red-400">{selectedAdvance.rejection_reason}</span>
                </div>
              )}
              {selectedAdvance.cancellation_reason && (
                <div className="col-span-2">
                  <span className="text-gray-500 dark:text-gray-400">Motivo do cancelamento: </span>
                  <span className="text-red-400">{selectedAdvance.cancellation_reason}</span>
                </div>
              )}
            </div>

            <div>
              <h4 className="text-sm font-semibold mb-3 dark:text-gray-300">Histórico</h4>
              {modalLoading ? (
                <p className="text-sm text-gray-400">Carregando histórico...</p>
              ) : histories.length === 0 ? (
                <p className="text-sm text-gray-400">Nenhum registro no histórico.</p>
              ) : (
                <div className="space-y-3">
                  {histories.map((h) => (
                    <div key={h.id} className="flex items-start gap-3 border-l-2 border-brand pl-3">
                      <div className="flex-1">
                        <p className="text-sm font-medium dark:text-white">{h.action}</p>
                        {h.note && (
                          <p className="text-xs text-gray-500 dark:text-gray-400 mt-1">{h.note}</p>
                        )}
                        <p className="text-xs text-gray-400 mt-1">
                          {h.user_type} • {formatDate(h.created_at)}
                        </p>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Botões de ação — status pendente */}
            {selectedAdvance.status === 'Pending' && (
              <div className="flex gap-3 pt-2 border-t border-gray-200 dark:border-gray-700">
                {isAdmin && (
                  <>
                    <Button
                      className="flex-1"
                      onClick={() => { setActionError(''); setShowApproveConfirm(true) }}
                    >
                      Aprovar
                    </Button>
                    <Button
                      variant="danger"
                      className="flex-1"
                      onClick={() => { setActionError(''); setRejectReason(''); setShowRejectModal(true) }}
                    >
                      Recusar
                    </Button>
                  </>
                )}
                {!isAdmin && (
                  <Button
                    variant="danger"
                    className="flex-1"
                    onClick={() => { setActionError(''); setCancelReason(''); setShowCancelModal(true) }}
                  >
                    Cancelar Solicitação
                  </Button>
                )}
              </div>
            )}
          </div>
        )}
      </Modal>

      {/* Modal de confirmação de aprovação */}
      <Modal
        isOpen={showApproveConfirm}
        onClose={() => setShowApproveConfirm(false)}
        title="Confirmar Aprovação"
        size="sm"
      >
        <div className="space-y-4">
          <div className="flex items-start gap-3">
            <AlertTriangle size={24} className="text-yellow-500 mt-0.5 shrink-0" />
            <div>
              <p className="text-sm dark:text-gray-300">
                Tem certeza que deseja aprovar esta antecipação de <strong className="text-white">{formatCurrency(selectedAdvance?.gross_amount ?? 0)}</strong>?
              </p>
              <p className="text-xs text-gray-400 mt-2">
                O valor líquido de {formatCurrency(selectedAdvance?.net_amount ?? 0)} será processado e liberado ao creator.
              </p>
            </div>
          </div>

          {actionError && (
            <div className="flex items-center gap-2 text-sm text-red-400">
              <AlertCircle size={16} />
              <span>{actionError}</span>
            </div>
          )}

          <div className="flex gap-3 justify-end">
            <Button variant="ghost" onClick={() => setShowApproveConfirm(false)}>Cancelar</Button>
            <Button onClick={handleApprove} loading={actionLoading}>Confirmar Aprovação</Button>
          </div>
        </div>
      </Modal>

      {/* Modal de recusa com motivo */}
      <Modal
        isOpen={showRejectModal}
        onClose={() => setShowRejectModal(false)}
        title="Recusar Antecipação"
        size="sm"
      >
        <div className="space-y-4">
          <p className="text-sm text-gray-500 dark:text-gray-400">
            Selecione o motivo da recusa da antecipação de <strong className="text-white">{formatCurrency(selectedAdvance?.gross_amount ?? 0)}</strong>.
          </p>

          <div className="space-y-2">
            {[
              'Documentação insuficiente',
              'Saldo pendente insuficiente',
              'Solicitação duplicada',
              'Creator com pendências',
              'Valor fora da política de antecipação',
            ].map((reason) => (
              <label
                key={reason}
                className={`flex items-center gap-3 rounded-lg border p-3 cursor-pointer transition-colors ${
                  rejectReason === reason
                    ? 'border-red-500 bg-red-500/10'
                    : 'border-gray-600 hover:border-gray-500'
                }`}
              >
                <input
                  type="radio"
                  name="reject-reason"
                  value={reason}
                  checked={rejectReason === reason}
                  onChange={() => { setRejectReason(reason); setActionError('') }}
                  className="accent-red-500"
                />
                <span className="text-sm dark:text-gray-300">{reason}</span>
              </label>
            ))}
          </div>

          {actionError && (
            <div className="flex items-center gap-2 text-sm text-red-400">
              <AlertCircle size={16} />
              <span>{actionError}</span>
            </div>
          )}

          <div className="flex gap-3 justify-end">
            <Button variant="ghost" onClick={() => setShowRejectModal(false)}>Cancelar</Button>
            <Button variant="danger" onClick={handleReject} loading={actionLoading}>Confirmar Recusa</Button>
          </div>
        </div>
      </Modal>

      {/* Modal de cancelamento — creator */}
      <Modal
        isOpen={showCancelModal}
        onClose={() => setShowCancelModal(false)}
        title="Cancelar Antecipação"
        size="sm"
      >
        <div className="space-y-4">
          <p className="text-sm text-gray-500 dark:text-gray-400">
            Informe o motivo do cancelamento da antecipação de <strong className="text-white">{formatCurrency(selectedAdvance?.gross_amount ?? 0)}</strong>.
          </p>

          <Input
            label="Motivo do cancelamento"
            type="text"
            placeholder="Informe o motivo..."
            value={cancelReason}
            onChange={(e) => { setCancelReason(e.target.value); setActionError('') }}
          />

          {actionError && (
            <div className="flex items-center gap-2 text-sm text-red-400">
              <AlertCircle size={16} />
              <span>{actionError}</span>
            </div>
          )}

          <div className="flex gap-3 justify-end">
            <Button variant="ghost" onClick={() => setShowCancelModal(false)}>Voltar</Button>
            <Button variant="danger" onClick={handleCancel} loading={actionLoading}>Confirmar Cancelamento</Button>
          </div>
        </div>
      </Modal>

      <AdvanceRequestModal
        isOpen={showAdvanceModal}
        onClose={() => setShowAdvanceModal(false)}
        onSuccess={fetchData}
      />

      <AdvanceSimulationModal
        isOpen={showSimulationModal}
        onClose={() => setShowSimulationModal(false)}
      />

      <SuccessModal
        isOpen={!!successMessage}
        onClose={() => setSuccessMessage('')}
        title={successMessage}
      />
    </div>
  )
}
