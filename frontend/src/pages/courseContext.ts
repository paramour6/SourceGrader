import type { Assignment, Course, Submission } from '../types'

/** Data the course layout shares with nested routes such as the assignment view. */
export interface CourseContext {
  /** The course being viewed. */
  course: Course
  /** The course's assignments. */
  assignments: Assignment[]
  /** The logged in student's submissions in this course. */
  submissions: Submission[]
  /** Called after a submission is saved so the course layout can update its list. */
  onSubmitted: (submission: Submission) => void
}
