import { useContext } from 'react'
import { AuthContext } from './AuthContext'

/** Returns the auth context, throwing if used outside an AuthProvider. */
export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>.')
  return context
}
