import type { Submission } from '../types'
import { request } from './client'

/** Fetches the logged in student's submissions for a course. */
export const getMySubmissions = (token: string, courseId: number) =>
  request<Submission[]>('GET', `/api/courses/${courseId}/submissions/mine`, { token })

/** Submits (or resubmits) the logged in student's work for an assignment. */
export const submitAssignment = (token: string, assignmentId: number, body: { notes?: string }) =>
  request<Submission>('POST', `/api/assignments/${assignmentId}/submission`, { token, body })
