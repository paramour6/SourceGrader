import { Navigate, Outlet, useLocation } from 'react-router-dom'
import type { UserRole } from '../types'
import { useAuth } from './useAuth'

/** Route guard that redirects unauthenticated users to login and users without an allowed role home. */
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
