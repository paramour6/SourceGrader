import { createContext } from 'react'
import type { User } from '../types'

/** Auth state and actions shared through AuthContext. */
export interface AuthContextValue {
  // JWT for the logged in user or null.
  token: string | null
  /** The logged in user, or null when logged out. */
  user: User | null
  /** Whether a user is currently logged in. */
  isAuthenticated: boolean
  /** Logs in with the given credentials, rejecting on failure. */
  login: (username: string, password: string) => Promise<void>
  /** Logs out, optionally recording a message to show on the login page. */
  logout: (message?: string) => void
  /** Message explaining why the user was logged out, if any. */
  logoutMessage: string | null
}

/** Context carrying the auth state; null outside an AuthProvider. */
export const AuthContext = createContext<AuthContextValue | null>(null)
