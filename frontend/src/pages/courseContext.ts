import type { Assignment, Course, Submission } from '../types'

/** Data the course layout shares with nested routes such as the assignment view. */
export interface CourseContext {
  course: Course
  assignments: Assignment[]
  submissions: Submission[]
  onSubmitted: (submission: Submission) => void
}
