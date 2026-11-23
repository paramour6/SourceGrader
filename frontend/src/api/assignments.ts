import type { Assignment, CreateAssignmentRequest } from '../types'
import { request } from './client'

/** Fetches a course's assignments in creation order. */
export const getCourseAssignments = (token: string, courseId: number) =>
  request<Assignment[]>('GET', `/api/courses/${courseId}/assignments`, { token })

/** Creates an assignment in a course. */
export const createAssignment = (token: string, courseId: number, body: CreateAssignmentRequest) =>
  request<Assignment>('POST', `/api/courses/${courseId}/assignments`, { token, body })

/** Deletes an assignment by id. */
export const deleteAssignment = (token: string, id: number) =>
  request<void>('DELETE', `/api/assignments/${id}`, { token })
