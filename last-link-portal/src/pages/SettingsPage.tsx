import { useState } from 'react'
import { Card } from '../components/ui/Card'
import { Button } from '../components/ui/Button'
import { Modal } from '../components/ui/Modal'
import { syncUsers } from '../services/api'
import { RefreshCw, CheckCircle, AlertCircle, AlertTriangle } from 'lucide-react'

export function SettingsPage() {
  const [showConfirm, setShowConfirm] = useState(false)
  const [loading, setLoading] = useState(false)
  const [result, setResult] = useState<{ synced: number; message: string } | null>(null)
  const [error, setError] = useState('')

  async function handleSync() {
    setLoading(true)
    setError('')
    setResult(null)

    try {
      const response = await syncUsers()
      setResult(response)
    } catch (err: unknown) {
      const axiosError = err as { response?: { data?: { detail?: string } } }
      setError(axiosError.response?.data?.detail ?? 'Erro ao sincronizar usuários.')
    } finally {
      setLoading(false)
      setShowConfirm(false)
    }
  }

  return (
    <div>
      <h2 className="mb-6 text-2xl font-bold text-gray-900 dark:text-white">
        Configurações
      </h2>

      <div className="max-w-2xl space-y-6">
        <Card title="Sincronização de Usuários">
          <p className="text-sm text-gray-500 dark:text-gray-400 mb-4">
            Sincroniza todos os usuários da plataforma com os demais serviços via Service Bus.
            Útil quando novos serviços são adicionados ou quando há divergência entre as bases de dados.
          </p>

          <Button onClick={() => setShowConfirm(true)}>
            <RefreshCw size={16} className="mr-2" />
            Sincronizar Usuários
          </Button>

          {result && (
            <div className="mt-4 flex items-center gap-2 text-sm text-green-500">
              <CheckCircle size={16} />
              <span>{result.message}</span>
            </div>
          )}

          {error && (
            <div className="mt-4 flex items-center gap-2 text-sm text-red-400">
              <AlertCircle size={16} />
              <span>{error}</span>
            </div>
          )}
        </Card>
      </div>

      {/* Modal de confirmação */}
      <Modal
        isOpen={showConfirm}
        onClose={() => setShowConfirm(false)}
        title="Confirmar Sincronização"
        size="sm"
      >
        <div className="space-y-4">
          <div className="flex items-start gap-3">
            <AlertTriangle size={24} className="text-yellow-500 mt-0.5 shrink-0" />
            <div>
              <p className="text-sm dark:text-gray-300">
                Todos os usuários serão publicados no Service Bus para sincronização com os demais serviços da plataforma.
              </p>
              <p className="text-xs text-gray-400 mt-2">
                Esta operação é segura e idempotente — usuários já existentes nos serviços de destino serão apenas atualizados.
              </p>
            </div>
          </div>

          <div className="flex gap-3 justify-end pt-2">
            <Button variant="ghost" onClick={() => setShowConfirm(false)}>
              Cancelar
            </Button>
            <Button onClick={handleSync} loading={loading}>
              Confirmar Sincronização
            </Button>
          </div>
        </div>
      </Modal>
    </div>
  )
}
