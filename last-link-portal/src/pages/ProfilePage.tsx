import { useAuth } from '../hooks/useAuth'
import { Card } from '../components/ui/Card'
import { Badge } from '../components/ui/Badge'

export function ProfilePage() {
  const { user } = useAuth()

  if (!user) return null

  return (
    <div>
      <h2 className="mb-6 text-2xl font-bold text-gray-900 dark:text-white">
        Perfil
      </h2>

      <Card className="max-w-lg">
        <div className="flex flex-col gap-4">
          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">Nome</p>
            <p className="text-lg font-medium text-gray-900 dark:text-white">
              {user.name}
            </p>
          </div>
          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">E-mail</p>
            <p className="text-lg font-medium text-gray-900 dark:text-white">
              {user.email}
            </p>
          </div>
          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">Perfil</p>
            <div className="mt-1">
              <Badge variant={user.role === 'Creator' ? 'success' : 'info'}>
                {user.role}
              </Badge>
            </div>
          </div>
        </div>
      </Card>
    </div>
  )
}
