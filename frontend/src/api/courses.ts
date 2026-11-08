import type { Course, CreateCourseRequest, User } from '../types'
import { request } from './client'

export const getMyCourses = (token: string) => request<Course[]>('GET', '/api/courses', { token })

export const getCourse = (token: string, id: number) => request<Course>('GET', `/api/courses/${id}`, { token })

export const createCourse = (token: string, body: CreateCourseRequest) =>
  request<Course>('POST', '/api/courses', { token, body })

export const deleteCourse = (token: string, id: number) => request<void>('DELETE', `/api/courses/${id}`, { token })

export const getCourseStudents = (token: string, id: number) =>
  request<User[]>('GET', `/api/courses/${id}/students`, { token })

export const joinCourse = (token: string, code: string) =>
  request<Course>('POST', '/api/courses/join', { token, body: { code } })

export const leaveCourse = (token: string, id: number) =>
  request<void>('DELETE', `/api/courses/${id}/enrollment`, { token })
