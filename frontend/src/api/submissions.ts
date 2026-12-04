import type {
  CreateFeedbackRequest,
  CriteriaScoreInput,
  Feedback,
  RosterEntry,
  Rubric,
  RubricCriteriaInput,
  Submission,
  SubmissionDetail,
} from '../types'
import { request } from './client'

/** A file chosen for upload with the path it should have inside the submission. */
export interface UploadItem {
  /** The file to upload. */
  file: File
  /** Path relative to the submission root, for example "src/index.ts". */
  path: string
}

/** Fetches the logged in student's submissions for a course. */
export const getMySubmissions = (token: string, courseId: number) =>
  request<Submission[]>('GET', `/api/courses/${courseId}/submissions/mine`, { token })

/** Submits (or resubmits) the logged in student's source code files for an assignment. */
export function submitAssignment(token: string, assignmentId: number, items: UploadItem[], notes?: string) {
  const form = new FormData()
  for (const { file, path } of items) {
    form.append('files', file, file.name)
    form.append('paths', path)
  }
  if (notes) form.append('notes', notes)
  return request<Submission>('POST', `/api/assignments/${assignmentId}/submission`, { token, form })
}

/** Fetches every student of the assignment's course with their submission status (instructors). */
export const getAssignmentRoster = (token: string, assignmentId: number) =>
  request<RosterEntry[]>('GET', `/api/assignments/${assignmentId}/submissions`, { token })

/** Fetches a submission with its files, grade, and feedback. */
export const getSubmission = (token: string, id: number) =>
  request<SubmissionDetail>('GET', `/api/submissions/${id}`, { token })

/** Fetches the text of one file of a submission. */
export const getSubmissionFile = (token: string, submissionId: number, fileId: number) =>
  request<string>('GET', `/api/submissions/${submissionId}/files/${fileId}`, { token, text: true })

/** Leaves feedback on a file of a submission (instructors). */
export const addFeedback = (token: string, submissionId: number, body: CreateFeedbackRequest) =>
  request<Feedback>('POST', `/api/submissions/${submissionId}/feedback`, { token, body })

/** Deletes a feedback entry (instructors). */
export const deleteFeedback = (token: string, id: number) =>
  request<void>('DELETE', `/api/feedback/${id}`, { token })

/** Grades a submission against the rubric, which marks it as Graded (instructors). */
export const gradeSubmission = (token: string, submissionId: number, scores: CriteriaScoreInput[]) =>
  request<void>('PUT', `/api/submissions/${submissionId}/grade`, { token, body: { scores } })

/** Fetches an assignment's rubric, or undefined when it has none. */
export const getRubric = (token: string, assignmentId: number) =>
  request<Rubric | undefined>('GET', `/api/assignments/${assignmentId}/rubric`, { token })

/** Adds a rubric to an assignment (instructors). */
export const createRubric = (token: string, assignmentId: number, criteria: RubricCriteriaInput[]) =>
  request<Rubric>('POST', `/api/assignments/${assignmentId}/rubric`, { token, body: { criteria } })
