import type { Submission } from '../types'
import { request } from './client'

export const getMySubmissions = (token: string, courseId: number) =>
  request<Submission[]>('GET', `/api/courses/${courseId}/submissions/mine`, { token })

export const submitAssignment = (token: string, assignmentId: number, body: { notes?: string }) =>
  request<Submission>('POST', `/api/assignments/${assignmentId}/submission`, { token, body })
