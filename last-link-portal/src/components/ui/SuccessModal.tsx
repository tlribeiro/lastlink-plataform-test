import { Modal } from './Modal'
import { Button } from './Button'
import { CheckCircle } from 'lucide-react'

interface SuccessModalProps {
  isOpen: boolean
  onClose: () => void
  title?: string
  message?: string
  children?: React.ReactNode
}

export function SuccessModal({
  isOpen,
  onClose,
  title = 'Operação realizada!',
  message,
  children,
}: SuccessModalProps) {
  return (
    <Modal isOpen={isOpen} onClose={onClose} size="sm">
      <div className="text-center py-4">
        <CheckCircle size={48} className="text-green-500 mx-auto mb-4" />
        <h3 className="text-lg font-semibold dark:text-white mb-2">{title}</h3>
        {message && (
          <p className="text-sm text-gray-400 mb-4">{message}</p>
        )}
        {children && <div className="mb-4">{children}</div>}
        <Button className="w-full" onClick={onClose}>Fechar</Button>
      </div>
    </Modal>
  )
}
