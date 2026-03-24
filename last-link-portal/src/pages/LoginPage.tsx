import { useState, type FormEvent } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth'
import { Input } from '../components/ui/Input'
import { Button } from '../components/ui/Button'
import { Shield, UserCircle, AlertTriangle } from 'lucide-react'

const devUsers = [
  {
    label: 'Admin',
    description: 'Super Admin — acesso completo',
    email: 'admin@lastlink.com',
    password: 'Admin123!',
    icon: Shield,
    color: 'border-blue-500 hover:bg-blue-500/10',
    iconColor: 'text-blue-400',
  },
  {
    label: 'Creator',
    description: 'Creator Demo — visão do criador',
    email: 'creator@lastlink.com',
    password: 'Creator123!',
    icon: UserCircle,
    color: 'border-green-500 hover:bg-green-500/10',
    iconColor: 'text-green-400',
  },
]

export function LoginPage() {
  const { login, isAuthenticated } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  if (isAuthenticated) {
    return <Navigate to="/" replace />
  }

  function selectDevUser(devEmail: string, devPassword: string) {
    setEmail(devEmail)
    setPassword(devPassword)
    setError('')
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setError('')
    setLoading(true)

    try {
      await login({ email, password })
    } catch {
      setError('E-mail ou senha inválidos.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-dark-bg px-4">
      <div className="w-full max-w-md">
        <div className="rounded-2xl border border-gray-700 bg-dark-card p-8 shadow-xl">
          <div className="mb-8 flex justify-center">
            <img
              src="/last_link_logo.svg"
              alt="Last Link"
              className="h-12 brightness-0 invert"
            />
          </div>

          <h2 className="mb-2 text-center text-2xl font-bold text-white">
            Bem-vindo de volta
          </h2>
          <p className="mb-8 text-center text-sm text-gray-400">
            Acesse o painel de antecipações de recebíveis
          </p>

          <form onSubmit={handleSubmit} className="flex flex-col gap-5">
            <Input
              label="E-mail"
              type="email"
              placeholder="seu@email.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />
            <Input
              label="Senha"
              type="password"
              placeholder="********"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              required
            />

            {error && (
              <p className="text-center text-sm text-red-400">{error}</p>
            )}

            <Button type="submit" loading={loading} className="w-full mt-2">
              Entrar
            </Button>
          </form>
        </div>

        {/* Atalhos de desenvolvimento */}
        <div className="mt-6 rounded-2xl border border-yellow-600/30 bg-yellow-900/10 p-5">
          <div className="mb-4 flex items-center gap-2">
            <AlertTriangle size={16} className="text-yellow-500" />
            <span className="text-sm font-medium text-yellow-500">
              Ambiente de desenvolvimento
            </span>
          </div>
          <p className="mb-4 text-xs text-gray-400">
            Selecione um usuário abaixo para preencher automaticamente as credenciais e facilitar os testes.
          </p>

          <div className="grid grid-cols-2 gap-3">
            {devUsers.map((user) => (
              <button
                key={user.email}
                type="button"
                onClick={() => selectDevUser(user.email, user.password)}
                className={`flex flex-col items-center gap-2 rounded-xl border bg-transparent p-4 transition-all cursor-pointer ${user.color}`}
              >
                <user.icon size={28} className={user.iconColor} />
                <span className="text-sm font-semibold text-white">{user.label}</span>
                <span className="text-[10px] text-gray-400 text-center leading-tight">
                  {user.description}
                </span>
              </button>
            ))}
          </div>
        </div>
      </div>
    </div>
  )
}
