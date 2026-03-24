import { Card } from '../components/ui/Card'

export function TaxesPage() {
  return (
    <div>
      <h2 className="mb-6 text-2xl font-bold text-gray-900 dark:text-white">
        Taxas
      </h2>

      <Card>
        <p className="text-gray-500 dark:text-gray-400">
          Configuração de taxas de antecipação. Somente administradores podem acessar esta página.
        </p>
      </Card>
    </div>
  )
}
