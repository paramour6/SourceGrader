import type { ChangePasswordRequest, UpdateProfileRequest, User } from '../types'
import { request } from './client'

/** Fetches the logged in user's profile. */
export const getCurrentUser = (token: string) => request<User>('GET', '/api/users/me', { token })

/** Updates the logged in user's profile. */
export const updateProfile = (token: string, body: UpdateProfileRequest) =>
  request<User>('PUT', '/api/users/me', { token, body })

/** Changes the logged in user's password. */
export const changePassword = (token: string, body: ChangePasswordRequest) =>
  request<void>('PUT', '/api/users/me/password', { token, body })
