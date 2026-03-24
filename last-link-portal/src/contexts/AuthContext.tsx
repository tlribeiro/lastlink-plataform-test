import { createContext, useState, useEffect, useCallback, type ReactNode } from 'react'
import { login as apiLogin } from '../services/api'
import type { User, UserRole, LoginRequest } from '../types'

interface AuthContextValue {
  user: User | null
  token: string | null
  isAuthenticated: boolean
  login: (data: LoginRequest) => Promise<void>
  logout: () => void
}

export const AuthContext = createContext<AuthContextValue>({
  user: null,
  token: null,
  isAuthenticated: false,
  login: async () => {},
  logout: () => {},
})

function parseJwt(token: string): Record<string, string> | null {
  try {
    const base64Url = token.split('.')[1]
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/')
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    )
    return JSON.parse(jsonPayload)
  } catch {
    return null
  }
}

function isTokenExpired(token: string): boolean {
  const payload = parseJwt(token)
  if (!payload?.exp) return true
  return Date.now() >= Number(payload.exp) * 1000
}

function userFromToken(token: string): User | null {
  const payload = parseJwt(token)
  if (!payload) return null
  return {
    id: payload.sub ?? '',
    name: payload.name ?? payload.unique_name ?? '',
    email: payload.email ?? '',
    role: (payload.role ?? payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ?? 'Creator') as UserRole,
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(null)
  const [user, setUser] = useState<User | null>(null)

  useEffect(() => {
    const storedToken = localStorage.getItem('token')
    if (storedToken && !isTokenExpired(storedToken)) {
      setToken(storedToken)
      setUser(userFromToken(storedToken))
    } else {
      localStorage.removeItem('token')
    }
  }, [])

  const login = useCallback(async (data: LoginRequest) => {
    const response = await apiLogin(data)
    const jwt = response.token
    localStorage.setItem('token', jwt)
    setToken(jwt)
    setUser(userFromToken(jwt))
  }, [])

  const logout = useCallback(() => {
    localStorage.removeItem('token')
    setToken(null)
    setUser(null)
  }, [])

  return (
    <AuthContext.Provider
      value={{
        user,
        token,
        isAuthenticated: !!token,
        login,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}
