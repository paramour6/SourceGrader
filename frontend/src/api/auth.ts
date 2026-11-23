import type { LoginResponse, RegisterRequest, User } from '../types'
import { request } from './client'

/** Creates a new user account. */
export const register = (body: RegisterRequest) => request<User>('POST', '/api/auth/register', { body })

/** Exchanges a username and password for a JWT and the user's details. */
export const login = (username: string, password: string) =>
  request<LoginResponse>('POST', '/api/auth/login', { body: { username, password } })
