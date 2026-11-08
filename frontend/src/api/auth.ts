import type { LoginResponse, RegisterRequest, User } from '../types'
import { request } from './client'

export const register = (body: RegisterRequest) => request<User>('POST', '/api/auth/register', { body })

export const login = (username: string, password: string) =>
  request<LoginResponse>('POST', '/api/auth/login', { body: { username, password } })
