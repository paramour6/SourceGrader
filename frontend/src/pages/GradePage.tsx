import { useEffect, useState, type SubmitEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { getRubric, getSubmission, gradeSubmission } from '../api/submissions'
import { ApiError, errorMessage } from '../api/client'
import { useAuth } from '../auth/useAuth'
import type { Rubric, SubmissionDetail } from '../types'

/** Validates the submission id from the route and loads the submission with its assignment's rubric. */
export function GradePage() {
  const { submissionId } = useParams()
  const id = Number(submissionId)
  const { token, logout } = useAuth()
  const [loaded, setLoaded] = useState<{ detail: SubmissionDetail; rubric: Rubric | null } | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)

  useEffect(() => {
    if (!token || !Number.isInteger(id)) return
    let cancelled = false
    getSubmission(token, id)
      .then(async (detail) => ({ detail, rubric: (await getRubric(token, detail.assignmentId)) ?? null }))
      .then((result) => { if (!cancelled) setLoaded(result) })
      .catch((err: unknown) => {
        if (cancelled) return
        if (err instanceof ApiError && err.status === 401) logout('Your session ended. Please log in again.')
        else setLoadError(errorMessage(err, 'Unable to load the submission.'))
      })
    return () => { cancelled = true }
  }, [token, id, logout])

  if (!Number.isInteger(id)) return <p className="error">Invalid submission.</p>
  if (loadError) return <p className="error" role="alert">{loadError}</p>
  if (!loaded || !token) return <p>Loading…</p>

  return <GradeForm token={token} detail={loaded.detail} rubric={loaded.rubric} />
}

/** Props for GradeForm. */
interface Props {
  /** JWT of the logged in instructor. */
  token: string
  /** The submission being graded. */
  detail: SubmissionDetail
  /** The assignment's rubric, or null when it has none. */
  rubric: Rubric | null
}

/** A score being entered; points are kept as text so the field can be empty while typing. */
interface Entry {
  /** Points as typed. */
  points: string
  /** Optional comment. */
  message: string
}

/** One row per rubric criteria for the instructor to enter points, then submits the grade. */
function GradeForm({ token, detail, rubric }: Props) {
  const navigate = useNavigate()
  const previous = new Map(detail.grade?.criteria.map((c) => [c.rubricCriteriaId, c]))
  const [entries, setEntries] = useState<Record<number, Entry>>(() =>
    Object.fromEntries((rubric?.criteria ?? []).map((c) => [
      c.id,
      { points: previous.get(c.id)?.pointsReceived.toString() ?? '', message: previous.get(c.id)?.message ?? '' },
    ])))
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  const reviewPath = `/submissions/${detail.id}`

  if (!rubric) {
    return (
      <div className="card">
        <h1>Grade {detail.studentName}</h1>
        <p>This assignment has no rubric yet. Add a rubric on the assignment page, then come back to grade.</p>
        <div className="button-row">
          <Link to={`/courses/${detail.courseId}/assignments/${detail.assignmentId}`} className="button-link">Go to assignment</Link>
          <Link to={reviewPath} className="button-link button-plain">Back to files</Link>
        </div>
      </div>
    )
  }

  const total = rubric.criteria.reduce((sum, c) => sum + (Number(entries[c.id].points) || 0), 0)

  const update = (id: number, change: Partial<Entry>) => setEntries((current) => ({ ...current, [id]: { ...current[id], ...change } }))

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!rubric) return
    setError(null)
    setSaving(true)
    try {
      await gradeSubmission(token, detail.id, rubric.criteria.map((c) => ({
        rubricCriteriaId: c.id,
        pointsReceived: Number(entries[c.id].points),
        message: entries[c.id].message.trim() || undefined,
      })))
      navigate(`/courses/${detail.courseId}/assignments/${detail.assignmentId}`)
    } catch (err) {
      setError(errorMessage(err, 'Unable to save the grade.'))
      setSaving(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit}>
      <Link to={reviewPath}>← Back to files</Link>
      <div className="page-header">
        <h1>Grade {detail.studentName}</h1>
        <span className="score">{total} / {rubric.pointsTotal}</span>
      </div>
      <p className="muted">{detail.assignmentName} · {detail.feedback.length} comment{detail.feedback.length === 1 ? '' : 's'} left</p>

      <ul className="grade-list">
        {rubric.criteria.map((c) => (
          <li key={c.id} className="grade-row">
            <div className="grade-criteria">
              <span className="rubric-name">{c.name}</span>
              {c.description && <span className="muted">{c.description}</span>}
              <input
                aria-label={`Comment for ${c.name}`}
                placeholder="Comment (optional)"
                maxLength={1000}
                value={entries[c.id].message}
                onChange={(e) => update(c.id, { message: e.target.value })}
              />
            </div>
            <label className="grade-points">
              Points (max {c.pointsWorth})
              <input
                type="number"
                min={0}
                max={c.pointsWorth}
                step={1}
                required
                value={entries[c.id].points}
                onChange={(e) => update(c.id, { points: e.target.value })}
              />
            </label>
          </li>
        ))}
      </ul>

      {error && <p className="error" role="alert">{error}</p>}
      <div className="button-row">
        <button type="submit" className="button-grade" disabled={saving}>Submit grade</button>
      </div>
    </form>
  )
}
