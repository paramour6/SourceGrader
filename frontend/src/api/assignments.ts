import type { Assignment, CreateAssignmentRequest } from '../types'
import { request } from './client'

export const getCourseAssignments = (token: string, courseId: number) =>
  request<Assignment[]>('GET', `/api/courses/${courseId}/assignments`, { token })

export const createAssignment = (token: string, courseId: number, body: CreateAssignmentRequest) =>
  request<Assignment>('POST', `/api/courses/${courseId}/assignments`, { token, body })

export const deleteAssignment = (token: string, id: number) =>
  request<void>('DELETE', `/api/assignments/${id}`, { token })
