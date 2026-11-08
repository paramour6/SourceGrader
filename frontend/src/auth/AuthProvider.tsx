import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { login as loginRequest } from '../api/auth'
import type { User } from '../types'
import { AuthContext, type AuthContextValue } from './AuthContext'

interface Session {
  token: string
  expiresAt: number
  user: User
}

const MAX_TIMEOUT_MS = 2_147_483_647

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
