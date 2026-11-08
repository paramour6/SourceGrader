import type { ChangePasswordRequest, UpdateProfileRequest, User } from '../types'
import { request } from './client'

export const getCurrentUser = (token: string) => request<User>('GET', '/api/users/me', { token })

export const updateProfile = (token: string, body: UpdateProfileRequest) =>
  request<User>('PUT', '/api/users/me', { token, body })

export const changePassword = (token: string, body: ChangePasswordRequest) =>
  request<void>('PUT', '/api/users/me/password', { token, body })
