import { useState } from 'react'
import { Link, useOutletContext, useParams } from 'react-router-dom'
import { RubricSection } from '../components/RubricSection'
import { StatusBadge } from '../components/StatusBadge'
import { StudentSubmissions } from '../components/StudentSubmissions'
import { SubmissionUploader } from '../components/SubmissionUploader'
import { useAuth } from '../auth/useAuth'
import { formatSize } from '../lib/format'
import type { Assignment, Submission } from '../types'
import type { CourseContext } from './courseContext'

/** Shows the assignment selected in the route, or an error if it is not in the course. */
export function AssignmentPage() {
  const { assignmentId } = useParams()
  const { assignments, submissions, onSubmitted } = useOutletContext<CourseContext>()
  const assignment = assignments.find((a) => a.id === Number(assignmentId))

  if (!assignment) return <p className="error">Assignment not found.</p>

  // Keyed so that the selected files and notes reset when switching assignments.
  return (
    <AssignmentView
      key={assignment.id}
      assignment={assignment}
      submission={submissions.find((s) => s.assignmentId === assignment.id) ?? null}
      onSubmitted={onSubmitted}
    />
  )
}

/** Props for AssignmentView. */
interface ViewProps {
  /** The assignment being shown. */
  assignment: Assignment
  /** The logged in student's submission for it, if any. */
  submission: Submission | null
  /** Called with the saved submission after a successful submit. */
  onSubmitted: (submission: Submission) => void
}

/** Assignment details: the upload form for students, the rubric and student submissions for the instructor. */
function AssignmentView({ assignment, submission, onSubmitted }: ViewProps) {
  const { token, user } = useAuth()

  const isStudent = user?.role === 'Student'
  const [loadedAt] = useState(() => Date.now())
  const ended = new Date(assignment.endDate).getTime() < loadedAt
  const graded = submission?.status === 'Graded'

  return (
    <div className="stack">
      <div className="card">
        <div className="page-header">
          <h1>{assignment.name}</h1>
          {isStudent && <StatusBadge status={submission?.status ?? 'NotSubmitted'} />}
        </div>
        <p>{assignment.description || <span className="muted">No description.</span>}</p>
        <p className="muted">
          Opens {new Date(assignment.startDate).toLocaleString()} · Due {new Date(assignment.endDate).toLocaleString()}
        </p>
        {submission && (
          <p className="muted">
            Last submitted {new Date(submission.date).toLocaleString()} · {submission.fileCount} file{submission.fileCount === 1 ? '' : 's'}, {formatSize(submission.totalSizeBytes)}
          </p>
        )}
      </div>

      {token && <RubricSection token={token} assignmentId={assignment.id} canEdit={!isStudent} />}

      {!isStudent && token && <StudentSubmissions token={token} assignmentId={assignment.id} />}

      {isStudent && token && (
        <div className="card">
          <h2>Your submission</h2>
          {graded ? (
            <>
              <p>Graded: <strong>{submission.pointsReceived} points</strong>. Your submission can no longer be changed.</p>
              <div className="button-row">
                <Link to={`/submissions/${submission.id}`} className="button-link">View grade and feedback</Link>
              </div>
            </>
          ) : ended ? (
            <p className="error">This assignment has ended and no longer accepts submissions.</p>
          ) : (
            <>
              {submission && (
                <div className="button-row">
                  <Link to={`/submissions/${submission.id}`} className="button-link">View submitted files</Link>
                </div>
              )}
              <SubmissionUploader token={token} assignmentId={assignment.id} submission={submission} onSubmitted={onSubmitted} />
            </>
          )}
        </div>
      )}
    </div>
  )
}
