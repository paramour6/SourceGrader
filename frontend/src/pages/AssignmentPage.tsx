import { useRef, useState, type DragEvent } from 'react'
import { useOutletContext, useParams } from 'react-router-dom'
import { submitAssignment } from '../api/submissions'
import { errorMessage } from '../api/client'
import { useAuth } from '../auth/useAuth'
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

/** Formats a byte count as B, KB, or MB. */
function formatSize(bytes: number) {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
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

/** Assignment details with the submission form for students. */
function AssignmentView({ assignment, submission, onSubmitted }: ViewProps) {
  const { token, user } = useAuth()

  const inputRef = useRef<HTMLInputElement>(null)
  const [files, setFiles] = useState<File[]>([])
  const [notes, setNotes] = useState(submission?.notes ?? '')
  const [dragging, setDragging] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [justSubmitted, setJustSubmitted] = useState(false)

  const isStudent = user?.role === 'Student'
  const [loadedAt] = useState(() => Date.now())
  const ended = new Date(assignment.endDate).getTime() < loadedAt

  const addFiles = (incoming: FileList | null) => {
    if (!incoming) return
    setFiles((current) => {
      const known = new Set(current.map((f) => `${f.name}:${f.size}`))
      return [...current, ...Array.from(incoming).filter((f) => !known.has(`${f.name}:${f.size}`))]
    })
    setJustSubmitted(false)
  }

  const handleDrop = (event: DragEvent) => {
    event.preventDefault()
    setDragging(false)
    addFiles(event.dataTransfer.files)
  }

  async function handleSubmit() {
    if (!token) return
    setSubmitting(true)
    setError(null)
    try {
      // The selected files are not uploaded yet; only the submission itself is recorded.
      const saved = await submitAssignment(token, assignment.id, { notes: notes.trim() || undefined })
      onSubmitted(saved)
      setFiles([])
      setJustSubmitted(true)
    } catch (err) {
      setError(errorMessage(err, 'Unable to submit the assignment.'))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="stack">
      <div className="card">
        <div className="page-header">
          <h1>{assignment.name}</h1>
          {isStudent && (
            <span className={`status-badge ${submission ? 'status-submitted' : 'status-pending'}`}>
              {submission ? 'Submitted' : 'Not submitted'}
            </span>
          )}
        </div>
        <p>{assignment.description || <span className="muted">No description.</span>}</p>
        <p className="muted">
          Opens {new Date(assignment.startDate).toLocaleString()} · Due {new Date(assignment.endDate).toLocaleString()}
        </p>
        {submission && (
          <p className="muted">Last submitted {new Date(submission.date).toLocaleString()}</p>
        )}
      </div>

      {isStudent && (
        <div className="card">
          <h2>Your submission</h2>
          {ended ? (
            <p className="error">This assignment has ended and no longer accepts submissions.</p>
          ) : (
            <>
              <div
                className={`dropzone${dragging ? ' dropzone-active' : ''}`}
                onDragOver={(e) => { e.preventDefault(); setDragging(true) }}
                onDragLeave={() => setDragging(false)}
                onDrop={handleDrop}
              >
                <p>Drag and drop your files here</p>
                <p className="muted">or</p>
                <button type="button" className="button-plain" onClick={() => inputRef.current?.click()}>
                  Choose files
                </button>
                <input
                  ref={inputRef}
                  type="file"
                  multiple
                  hidden
                  onChange={(e) => { addFiles(e.target.files); e.target.value = '' }}
                />
              </div>

              {files.length > 0 && (
                <ul className="file-list">
                  {files.map((file) => (
                    <li key={`${file.name}:${file.size}`}>
                      <span className="file-name">{file.name}</span>
                      <span className="muted">{formatSize(file.size)}</span>
                      <button
                        type="button"
                        className="button-icon"
                        aria-label={`Remove ${file.name}`}
                        onClick={() => setFiles((current) => current.filter((f) => f !== file))}
                      >
                        ×
                      </button>
                    </li>
                  ))}
                </ul>
              )}

              <label>
                Notes for your instructor (optional)
                <textarea rows={3} maxLength={2000} value={notes} onChange={(e) => setNotes(e.target.value)} />
              </label>

              {error && <p className="error" role="alert">{error}</p>}
              {justSubmitted && <p className="notice" role="status">Assignment submitted.</p>}

              <div className="button-row">
                <button type="button" disabled={submitting} onClick={handleSubmit}>
                  {submission ? 'Resubmit' : 'Submit assignment'}
                </button>
              </div>
              <p className="muted">File upload is not enabled yet — submitting only marks the assignment as submitted.</p>
            </>
          )}
        </div>
      )}
    </div>
  )
}
