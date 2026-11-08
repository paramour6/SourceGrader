import { Navigate, Outlet, useLocation } from 'react-router-dom'
import type { UserRole } from '../types'
import { useAuth } from './useAuth'

export function RequireAuth({ roles }: { roles?: UserRole[] }) {
  const { isAuthenticated, user } = useAuth()
  const location = useLocation()

  if (!isAuthenticated || !user) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (roles && !roles.includes(user.role)) {
    return <Navigate to="/" replace />
  }

  return <Outlet />
}
