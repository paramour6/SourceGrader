import type { Course, CreateCourseRequest, User } from '../types'
import { request } from './client'

/** Fetches the courses the logged in user teaches or is enrolled in. */
export const getMyCourses = (token: string) => request<Course[]>('GET', '/api/courses', { token })

/** Fetches a single course by id. */
export const getCourse = (token: string, id: number) => request<Course>('GET', `/api/courses/${id}`, { token })

/** Creates a course owned by the logged in instructor. */
export const createCourse = (token: string, body: CreateCourseRequest) =>
  request<Course>('POST', '/api/courses', { token, body })

/** Deletes a course by id. */
export const deleteCourse = (token: string, id: number) => request<void>('DELETE', `/api/courses/${id}`, { token })

/** Fetches the students enrolled in a course. */
export const getCourseStudents = (token: string, id: number) =>
  request<User[]>('GET', `/api/courses/${id}/students`, { token })

/** Enrolls the logged in student in the course with the given join code. */
export const joinCourse = (token: string, code: string) =>
  request<Course>('POST', '/api/courses/join', { token, body: { code } })

/** Removes the logged in student's enrollment from a course. */
export const leaveCourse = (token: string, id: number) =>
  request<void>('DELETE', `/api/courses/${id}/enrollment`, { token })
