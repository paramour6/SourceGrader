import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { login as loginRequest } from '../api/auth'
import type { User } from '../types'
import { AuthContext, type AuthContextValue } from './AuthContext'

/** The logged in session, kept in memory only. */
interface Session {
  /** JWT for API requests. */
  token: string
  /** Token expiry as epoch milliseconds. */
  expiresAt: number
  /** The logged in user. */
  user: User
}

/** Largest delay setTimeout accepts (about 24.8 days). */
const MAX_TIMEOUT_MS = 2_147_483_647

/** Holds the login session in state and exposes it through AuthContext. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null)
  const [logoutMessage, setLogoutMessage] = useState<string | null>(null)

  const login = useCallback(async (username: string, password: string) => {
    const response = await loginRequest(username, password)
    setLogoutMessage(null)
    setSession({
      token: response.token,
      expiresAt: Date.parse(response.expiresAtUtc),
      user: response.user,
    })
  }, [])

  const logout = useCallback((message?: string) => {
    setLogoutMessage(message ?? null)
    setSession(null)
  }, [])

  // Sign out automatically when the token expires.
  useEffect(() => {
    if (!session) return
    const delay = Math.min(Math.max(session.expiresAt - Date.now(), 0), MAX_TIMEOUT_MS)
    const timer = setTimeout(() => logout('Your session expired. Please log in again.'), delay)
    return () => clearTimeout(timer)
  }, [session, logout])

  const value = useMemo<AuthContextValue>(
    () => ({
      token: session?.token ?? null,
      user: session?.user ?? null,
      isAuthenticated: session !== null,
      login,
      logout,
      logoutMessage,
    }),
    [session, login, logout, logoutMessage],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
