import { Settings, LogOut, Sun, Moon } from 'lucide-react'
import { useAuth } from '../../hooks/useAuth'
import { Badge } from '../ui/Badge'
import { useEffect, useState } from 'react'

export function Header() {
  const { user, logout } = useAuth()
  const [dark, setDark] = useState(() => {
    const stored = localStorage.getItem('theme')
    return stored ? stored === 'dark' : true
  })

  useEffect(() => {
    const root = document.documentElement
    if (dark) {
      root.classList.add('dark')
    } else {
      root.classList.remove('dark')
    }
    localStorage.setItem('theme', dark ? 'dark' : 'light')
  }, [dark])

  return (
    <header className="flex h-16 items-center justify-between border-b border-gray-200 bg-white px-6 dark:border-gray-700 dark:bg-dark-bg">
      <h1 className="text-lg font-semibold text-gray-900 dark:text-white">
        Painel de Antecipações de Recebíveis
      </h1>

      <div className="flex items-center gap-4">
        <button
          onClick={() => setDark(!dark)}
          className="rounded-lg p-2 text-gray-500 transition-colors hover:bg-gray-100 dark:text-gray-400 dark:hover:bg-dark-card"
          title={dark ? 'Modo claro' : 'Modo escuro'}
        >
          {dark ? <Sun size={18} /> : <Moon size={18} />}
        </button>

        {user && (
          <div className="flex items-center gap-3">
            <span className="text-sm font-medium text-gray-700 dark:text-gray-300">
              {user.name}
            </span>
            <Badge variant={user.role === 'Creator' ? 'success' : 'info'}>
              {user.role}
            </Badge>
          </div>
        )}

        <button className="rounded-lg p-2 text-gray-500 transition-colors hover:bg-gray-100 dark:text-gray-400 dark:hover:bg-dark-card">
          <Settings size={18} />
        </button>

        <button
          onClick={logout}
          className="rounded-lg p-2 text-gray-500 transition-colors hover:bg-red-50 hover:text-red-600 dark:text-gray-400 dark:hover:bg-red-900/20 dark:hover:text-red-400"
          title="Sair"
        >
          <LogOut size={18} />
        </button>
      </div>
    </header>
  )
}
