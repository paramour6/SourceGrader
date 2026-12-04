import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { addFeedback, deleteFeedback, getSubmission, getSubmissionFile } from '../api/submissions'
import { ApiError, errorMessage } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { CodeView } from '../components/CodeView'
import { GradeSummary } from '../components/GradeSummary'
import { StatusBadge } from '../components/StatusBadge'
import { describeTarget, type FeedbackTarget } from '../lib/feedback'
import { buildTreeRows, firstFile } from '../lib/fileTree'
import { formatSize } from '../lib/format'
import type { Feedback, SubmissionDetail } from '../types'

/** Validates the submission id from the route and loads the submission. */
export function SubmissionPage() {
  const { submissionId } = useParams()
  const id = Number(submissionId)
  const { token, logout } = useAuth()
  const [detail, setDetail] = useState<SubmissionDetail | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)

  useEffect(() => {
    if (!token || !Number.isInteger(id)) return
    let cancelled = false
    getSubmission(token, id)
      .then((loaded) => { if (!cancelled) setDetail(loaded) })
      .catch((err: unknown) => {
        if (cancelled) return
        if (err instanceof ApiError && err.status === 401) logout('Your session ended. Please log in again.')
        else setLoadError(errorMessage(err, 'Unable to load the submission.'))
      })
    return () => { cancelled = true }
  }, [token, id, logout])

  if (!Number.isInteger(id)) return <p className="error">Invalid submission.</p>
  if (loadError) return <p className="error" role="alert">{loadError}</p>
  if (!detail || !token) return <p>Loading…</p>

  return <ReviewView key={detail.id} token={token} detail={detail} onChange={setDetail} />
}

/** Props for ReviewView. */
interface ViewProps {
  /** JWT of the logged in user. */
  token: string
  /** The submission being reviewed. */
  detail: SubmissionDetail
  /** Called with the updated submission after feedback is added or removed. */
  onChange: (detail: SubmissionDetail) => void
}

/** File tree, code preview, and comment box for a submission; read-only for the student. */
function ReviewView({ token, detail, onChange }: ViewProps) {
  const { user } = useAuth()
  const isInstructor = user?.role === 'Instructor'

  const rows = buildTreeRows(detail.files)
  const [pickedId, setPickedId] = useState<number | null>(null)
  const selected = detail.files.find((f) => f.id === pickedId) ?? firstFile(rows)

  const [contents, setContents] = useState<Record<number, string>>({})
  const [fileError, setFileError] = useState<string | null>(null)
  const [target, setTarget] = useState<FeedbackTarget | null>(null)
  const [message, setMessage] = useState('')
  const [posting, setPosting] = useState(false)
  const [commentError, setCommentError] = useState<string | null>(null)

  const selectedId = selected?.id
  const loaded = selectedId !== undefined && selectedId in contents

  useEffect(() => {
    if (selectedId === undefined || loaded) return
    let cancelled = false
    getSubmissionFile(token, detail.id, selectedId)
      .then((text) => { if (!cancelled) { setContents((current) => ({ ...current, [selectedId]: text })); setFileError(null) } })
      .catch((err: unknown) => { if (!cancelled) setFileError(errorMessage(err, 'Unable to load the file.')) })
    return () => { cancelled = true }
  }, [token, detail.id, selectedId, loaded])

  function pickFile(id: number) {
    setPickedId(id)
    setTarget(null)
    setFileError(null)
    setCommentError(null)
  }

  async function handleAddComment() {
    if (!selected || !target || !message.trim()) return
    setPosting(true)
    setCommentError(null)
    try {
      const created = await addFeedback(token, detail.id, { fileUrl: selected.fileUrl, ...target, message: message.trim() })
      onChange({ ...detail, feedback: [...detail.feedback, created] })
      setMessage('')
      setTarget(null)
    } catch (err) {
      setCommentError(errorMessage(err, 'Unable to add the comment.'))
    } finally {
      setPosting(false)
    }
  }

  async function handleDeleteComment(comment: Feedback) {
    try {
      await deleteFeedback(token, comment.id)
      onChange({ ...detail, feedback: detail.feedback.filter((f) => f.id !== comment.id) })
    } catch (err) {
      setCommentError(errorMessage(err, 'Unable to delete the comment.'))
    }
  }

  const backTo = `/courses/${detail.courseId}/assignments/${detail.assignmentId}`
  const fileFeedback = detail.feedback.filter((f) => f.fileUrl === selected?.fileUrl)

  return (
    <div className="stack">
      <div className="card">
        <Link to={backTo}>← Back to {detail.assignmentName}</Link>
        <div className="page-header">
          <h1>{isInstructor ? detail.studentName : detail.assignmentName}</h1>
          <StatusBadge status={detail.status} />
        </div>
        <p className="muted">
          Submitted {new Date(detail.date).toLocaleString()} · {detail.files.length} file{detail.files.length === 1 ? '' : 's'}, {formatSize(detail.totalSizeBytes)}
        </p>
        {detail.notes && <p><strong>Notes:</strong> {detail.notes}</p>}
      </div>

      {detail.grade && <GradeSummary grade={detail.grade} />}

      <div className="card">
        <h2>Directory View for Submission:</h2>
        <div className="review">
          <nav className="file-tree" aria-label="Submission files">
            {rows.map((row) => row.kind === 'folder'
              ? <div key={`d:${row.path}`} className="tree-folder" style={{ paddingLeft: `${0.6 + row.depth * 1}rem` }}>/{row.name}</div>
              : (
                <button
                  key={row.file.id}
                  type="button"
                  className={`tree-file${row.file.id === selected?.id ? ' tree-file-selected' : ''}`}
                  style={{ paddingLeft: `${0.6 + row.depth * 1}rem` }}
                  title={`${row.file.path} (${formatSize(row.file.sizeBytes)})`}
                  onClick={() => pickFile(row.file.id)}
                >
                  {row.name}
                </button>
              ))}
          </nav>

          <div className="review-main">
            {fileError && <p className="error" role="alert">{fileError}</p>}
            {selected && loaded && (
              <div className="preview">
                <CodeView
                  key={selected.id}
                  text={contents[selected.id]}
                  feedback={fileFeedback}
                  target={isInstructor ? target : null}
                  onTargetChange={isInstructor ? setTarget : undefined}
                  onDeleteFeedback={isInstructor ? handleDeleteComment : undefined}
                />
              </div>
            )}
            {selected && !loaded && !fileError && <p>Loading…</p>}

            {isInstructor && (
              <div className="comment-box">
                <p className="muted">
                  {target
                    ? <>Add comment for: <strong>{describeTarget(target)}</strong></>
                    : 'Click a line number, click a character, or select text in the code to comment on it.'}
                </p>
                <textarea
                  rows={3}
                  maxLength={2000}
                  placeholder="Write a comment…"
                  disabled={!target}
                  value={message}
                  onChange={(e) => setMessage(e.target.value)}
                />
                {commentError && <p className="error" role="alert">{commentError}</p>}
                <div className="button-row">
                  <button type="button" disabled={!target || !message.trim() || posting} onClick={handleAddComment}>Add</button>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>

      {isInstructor && (
        <div className="button-row">
          <Link to={`/submissions/${detail.id}/grade`} className="button-link button-grade">
            {detail.grade ? 'Update grade' : 'Grade'}
          </Link>
        </div>
      )}
    </div>
  )
}
