import { createContext } from 'react'
import type { User } from '../types'

export interface AuthContextValue {
  // JWT for the logged in user or null.
  token: string | null
  user: User | null
  isAuthenticated: boolean
  login: (username: string, password: string) => Promise<void>
  logout: (message?: string) => void
  logoutMessage: string | null
}

export const AuthContext = createContext<AuthContextValue | null>(null)
