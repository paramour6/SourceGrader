export type UserRole = 'Student' | 'Instructor'

export interface User {
  id: number
  firstName: string
  lastName: string
  username: string
  emailAddress: string
  role: UserRole
  department: string | null
  major: string | null
}

export interface LoginResponse {
  token: string
  expiresAtUtc: string
  user: User
}

export interface RegisterRequest {
  firstName: string
  lastName: string
  username: string
  emailAddress: string
  password: string
  role: UserRole
  department?: string
  major?: string
}

export interface UpdateProfileRequest {
  firstName: string
  lastName: string
  username: string
  emailAddress: string
  department?: string
  major?: string
}

export interface ChangePasswordRequest {
  currentPassword: string
  newPassword: string
}

export interface Course {
  id: number
  name: string
  description: string
  department: string | null
  instructorName: string
  code: string | null
}

export interface CreateCourseRequest {
  name: string
  description?: string
  department?: string
}

export interface Assignment {
  id: number
  courseId: number
  name: string
  description: string
  startDate: string
  endDate: string
}

export interface CreateAssignmentRequest {
  name: string
  description?: string
  startDate: string
  endDate: string
}

export interface Submission {
  id: number
  assignmentId: number
  date: string
  notes: string | null
}
