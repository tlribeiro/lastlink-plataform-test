export type UserRole = 'Creator' | 'Admin'

export interface User {
  id: string
  name: string
  email: string
  role: UserRole
}

export interface AuthState {
  user: User | null
  token: string | null
  isAuthenticated: boolean
}

export interface LoginRequest {
  email: string
  password: string
}

export interface LoginResponse {
  token: string
  name: string
  email: string
  role: string
  expires_at: string
}

export interface MenuItem {
  label: string
  path: string
  icon: React.ComponentType<{ size?: number }>
  roles: UserRole[]
}
