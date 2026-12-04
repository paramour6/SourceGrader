import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { getAssignmentRoster } from '../api/submissions'
import { errorMessage } from '../api/client'
import { formatSize } from '../lib/format'
import type { RosterEntry } from '../types'

/** Props for StudentSubmissions. */
interface Props {
  /** JWT of the logged in instructor. */
  token: string
  /** Id of the assignment. */
  assignmentId: number
}

const STATUS_CLASS = {
  Graded: 'student-graded',
  Submitted: 'student-submitted',
  NotSubmitted: 'student-missing',
} as const

/** Every student of the course as a coloured box: dark green when graded, light yellow when submitted, red when missing. */
export function StudentSubmissions({ token, assignmentId }: Props) {
  const [roster, setRoster] = useState<RosterEntry[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    getAssignmentRoster(token, assignmentId)
      .then((loaded) => { if (!cancelled) setRoster(loaded) })
      .catch((err: unknown) => { if (!cancelled) setError(errorMessage(err, 'Unable to load the submissions.')) })
    return () => { cancelled = true }
  }, [token, assignmentId])

  if (error) return <p className="error" role="alert">{error}</p>
  if (!roster) return <p>Loading…</p>

  const submitted = roster.filter((r) => r.status !== 'NotSubmitted').length

  return (
    <div className="card">
      <h2>Submissions ({submitted} of {roster.length})</h2>
      {roster.length === 0 && <p className="muted">No students have joined this course yet.</p>}
      <ul className="student-list">
        {roster.map((entry) => {
          const content = (
            <>
              <span className="student-name">{entry.studentName}</span>
              <span className="student-detail">
                {entry.status === 'NotSubmitted'
                  ? 'Not submitted'
                  : `${new Date(entry.submittedAt!).toLocaleString()} · ${formatSize(entry.totalSizeBytes)}`}
              </span>
              <span className="student-detail">
                {entry.status === 'Graded' ? `Graded · ${entry.pointsReceived} pts` : entry.status === 'Submitted' ? 'Needs grading' : ''}
              </span>
            </>
          )
          return (
            <li key={entry.studentId}>
              {entry.submissionId === null
                ? <div className={`student-box ${STATUS_CLASS[entry.status]}`}>{content}</div>
                : <Link to={`/submissions/${entry.submissionId}`} className={`student-box ${STATUS_CLASS[entry.status]}`}>{content}</Link>}
            </li>
          )
        })}
      </ul>
    </div>
  )
}
