import { useState } from 'react'
import { NavLink } from 'react-router-dom'
import {
  LayoutDashboard,
  ArrowUpDown,
  Wallet,
  Receipt,
  UserCircle,
  Users,
  Percent,
  ChevronLeft,
  ChevronRight,
  Settings,
} from 'lucide-react'
import { useAuth } from '../../hooks/useAuth'
import { Logo } from './Logo'
import type { MenuItem } from '../../types'

const menuItems: MenuItem[] = [
  { label: 'Dashboard', path: '/', icon: LayoutDashboard, roles: ['Creator', 'Admin'] },
  { label: 'Antecipações', path: '/advances', icon: ArrowUpDown, roles: ['Creator', 'Admin'] },
  { label: 'Extrato', path: '/balance', icon: Receipt, roles: ['Creator'] },
  { label: 'Creators', path: '/creators', icon: Users, roles: ['Admin'] },
  { label: 'Taxas', path: '/taxes', icon: Percent, roles: ['Admin'] },
  { label: 'Configurações', path: '/settings', icon: Settings, roles: ['Admin'] },
  { label: 'Perfil', path: '/profile', icon: UserCircle, roles: ['Creator', 'Admin'] },
]

export function Sidebar() {
  const [collapsed, setCollapsed] = useState(false)
  const { user } = useAuth()

  const visibleItems = menuItems.filter(
    (item) => user && item.roles.includes(user.role)
  )

  return (
    <aside
      className={`flex h-screen flex-col bg-dark-sidebar text-white transition-all duration-300 ${
        collapsed ? 'w-20' : 'w-64'
      }`}
    >
      <div className="flex h-16 items-center justify-center border-b border-white/10 px-4">
        <Logo collapsed={collapsed} />
      </div>

      <nav className="flex-1 overflow-y-auto py-4">
        <ul className="flex flex-col gap-1 px-3">
          {visibleItems.map((item) => (
            <li key={item.path}>
              <NavLink
                to={item.path}
                end={item.path === '/'}
                className={({ isActive }) =>
                  `flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors duration-150 ${
                    isActive
                      ? 'bg-brand/15 text-brand'
                      : 'text-gray-400 hover:bg-white/5 hover:text-white'
                  } ${collapsed ? 'justify-center' : ''}`
                }
              >
                <item.icon size={20} />
                {!collapsed && <span>{item.label}</span>}
              </NavLink>
            </li>
          ))}
        </ul>
      </nav>

      <button
        onClick={() => setCollapsed(!collapsed)}
        className="flex h-12 items-center justify-center border-t border-white/10 text-gray-400 transition-colors hover:text-white"
      >
        {collapsed ? <ChevronRight size={20} /> : <ChevronLeft size={20} />}
      </button>
    </aside>
  )
}
