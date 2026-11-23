/** Role that determines what a user can see and do. */
export type UserRole = 'Student' | 'Instructor'

/** A registered user as returned by the API. */
export interface User {
  /** Unique user id. */
  id: number
  /** The user's given name. */
  firstName: string
  /** The user's family name. */
  lastName: string
  /** Unique login name. */
  username: string
  /** The user's email address. */
  emailAddress: string
  /** Whether the user is a student or an instructor. */
  role: UserRole
  /** Department of an instructor, null for students. */
  department: string | null
  /** Major of a student, null for instructors. */
  major: string | null
}

/** Response returned after a successful login. */
export interface LoginResponse {
  /** JWT used to authenticate later requests. */
  token: string
  /** UTC timestamp (ISO 8601) at which the token expires. */
  expiresAtUtc: string
  /** The logged in user. */
  user: User
}

/** Payload for creating a new account. */
export interface RegisterRequest {
  /** The user's given name. */
  firstName: string
  /** The user's family name. */
  lastName: string
  /** Unique login name. */
  username: string
  /** The user's email address. */
  emailAddress: string
  /** Plain-text password to hash on the server. */
  password: string
  /** Role to register the account with. */
  role: UserRole
  /** Department, for instructors. */
  department?: string
  /** Major, for students. */
  major?: string
}

/** Payload for updating the current user's profile. */
export interface UpdateProfileRequest {
  /** The user's given name. */
  firstName: string
  /** The user's family name. */
  lastName: string
  /** Unique login name. */
  username: string
  /** The user's email address. */
  emailAddress: string
  /** Department, for instructors. */
  department?: string
  /** Major, for students. */
  major?: string
}

/** Payload for changing the current user's password. */
export interface ChangePasswordRequest {
  /** The password currently in use. */
  currentPassword: string
  /** The password to switch to. */
  newPassword: string
}

/** A course as returned by the API. */
export interface Course {
  /** Unique course id. */
  id: number
  /** Course title. */
  name: string
  /** Course description. */
  description: string
  /** Department the course belongs to, if any. */
  department: string | null
  /** Display name of the owning instructor. */
  instructorName: string
  /** Join code, only present for the owning instructor. */
  code: string | null
}

/** Payload for creating a course. */
export interface CreateCourseRequest {
  /** Course title. */
  name: string
  /** Course description. */
  description?: string
  /** Department the course belongs to. */
  department?: string
}

/** An assignment belonging to a course. */
export interface Assignment {
  /** Unique assignment id. */
  id: number
  /** Id of the course the assignment belongs to. */
  courseId: number
  /** Assignment title. */
  name: string
  /** Assignment description. */
  description: string
  /** When the assignment opens (ISO 8601, UTC). */
  startDate: string
  /** When submissions close (ISO 8601, UTC). */
  endDate: string
}

/** Payload for creating an assignment. */
export interface CreateAssignmentRequest {
  /** Assignment title. */
  name: string
  /** Assignment description. */
  description?: string
  /** When the assignment opens (ISO 8601, UTC). */
  startDate: string
  /** When submissions close (ISO 8601, UTC). */
  endDate: string
}

/** A student's submission for an assignment. */
export interface Submission {
  /** Unique submission id. */
  id: number
  /** Id of the assignment submitted to. */
  assignmentId: number
  /** When the submission was made (ISO 8601, UTC). */
  date: string
  /** Optional notes from the student. */
  notes: string | null
}
