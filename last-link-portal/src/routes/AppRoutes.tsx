import { Routes, Route, Navigate } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth'
import { Layout } from '../components/layout/Layout'
import { LoginPage } from '../pages/LoginPage'
import { DashboardPage } from '../pages/DashboardPage'
import { AdvancesPage } from '../pages/AdvancesPage'
import { BalancePage } from '../pages/BalancePage'
import { TaxesPage } from '../pages/TaxesPage'
import { ProfilePage } from '../pages/ProfilePage'
import { CreatorsPage } from '../pages/CreatorsPage'
import { CreatorDetailPage } from '../pages/CreatorDetailPage'
import { SettingsPage } from '../pages/SettingsPage'

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const { isAuthenticated } = useAuth()

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />
  }

  return <>{children}</>
}

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />

      <Route
        element={
          <ProtectedRoute>
            <Layout />
          </ProtectedRoute>
        }
      >
        <Route path="/" element={<DashboardPage />} />
        <Route path="/advances" element={<AdvancesPage />} />
        <Route path="/balance" element={<BalancePage />} />
        <Route path="/taxes" element={<TaxesPage />} />
        <Route path="/creators" element={<CreatorsPage />} />
        <Route path="/creators/:id" element={<CreatorDetailPage />} />
        <Route path="/settings" element={<SettingsPage />} />
        <Route path="/profile" element={<ProfilePage />} />
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
