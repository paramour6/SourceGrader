import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { login as loginRequest } from '../api/auth'
import { ApiError } from '../api/client'
import type { User } from '../types'
import { AuthContext, type AuthContextValue } from './AuthContext'

/** The logged in session, stored for the lifetime of the browser tab. */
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
const SESSION_KEY = 'sourcegrader.session'

function isSession(value: unknown): value is Session {
  if (!value || typeof value !== 'object') return false
  const session = value as Record<string, unknown>
  if (typeof session.token !== 'string' || !session.token ||
      typeof session.expiresAt !== 'number' || !Number.isFinite(session.expiresAt) ||
      !session.user || typeof session.user !== 'object') return false
  const user = session.user as Record<string, unknown>
  return typeof user.id === 'number' &&
    typeof user.firstName === 'string' &&
    typeof user.lastName === 'string' &&
    typeof user.username === 'string' &&
    typeof user.emailAddress === 'string' &&
    (user.role === 'Student' || user.role === 'Instructor') &&
    (typeof user.department === 'string' || user.department === null) &&
    (typeof user.major === 'string' || user.major === null)
}

function loadSession(): Session | null {
  let stored: string | null
  try {
    stored = sessionStorage.getItem(SESSION_KEY)
  } catch (error) {
    console.error('Unable to read the saved session.', error)
    return null
  }
  if (!stored) return null

  let value: unknown
  try {
    value = JSON.parse(stored)
  } catch {
    console.warn('Discarding an invalid saved session.')
  }
  if (isSession(value) && value.expiresAt > Date.now()) return value

  if (value !== undefined && !isSession(value)) console.warn('Discarding an invalid saved session.')
  try {
    sessionStorage.removeItem(SESSION_KEY)
  } catch (error) {
    console.error('Unable to remove the saved session.', error)
  }
  return null
}

/** Holds the login session in state and exposes it through AuthContext. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(loadSession)
  const [logoutMessage, setLogoutMessage] = useState<string | null>(null)

  const login = useCallback(async (username: string, password: string) => {
    const response = await loginRequest(username, password)
    const newSession: Session = {
      token: response.token,
      expiresAt: Date.parse(response.expiresAtUtc),
      user: response.user,
    }
    if (!isSession(newSession) || newSession.expiresAt <= Date.now()) {
      throw new ApiError(0, 'The server returned an invalid or expired session. Please try again.')
    }
    try {
      sessionStorage.setItem(SESSION_KEY, JSON.stringify(newSession))
    } catch (error) {
      console.error('Unable to save the session.', error)
      throw new ApiError(0, 'Unable to save your session. Check your browser storage settings and try again.')
    }
    setLogoutMessage(null)
    setSession(newSession)
  }, [])

  const logout = useCallback((message?: string) => {
    try {
      sessionStorage.removeItem(SESSION_KEY)
    } catch (error) {
      console.error('Unable to remove the saved session.', error)
    }
    setLogoutMessage(message ?? null)
    setSession(null)
  }, [])

  // Sign out automatically when the token expires.
  useEffect(() => {
    if (!session) return
    let timer: ReturnType<typeof setTimeout>
    const scheduleExpiry = () => {
      const remaining = session.expiresAt - Date.now()
      if (remaining <= 0) {
        logout('Your session expired. Please log in again.')
      } else {
        timer = setTimeout(scheduleExpiry, Math.min(remaining, MAX_TIMEOUT_MS))
      }
    }
    scheduleExpiry()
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
