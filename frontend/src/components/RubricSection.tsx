import { useEffect, useState, type SubmitEvent } from 'react'
import { createRubric, getRubric } from '../api/submissions'
import { errorMessage } from '../api/client'
import type { Rubric, RubricCriteriaInput } from '../types'

/** Props for RubricSection. */
interface Props {
  /** JWT of the logged in user. */
  token: string
  /** Id of the assignment whose rubric is shown. */
  assignmentId: number
  /** Whether the user may add a rubric (the course's instructor). */
  canEdit: boolean
}

/** A criteria row being edited; points are kept as text so the field can be empty while typing. */
interface Draft {
  /** Criteria name. */
  name: string
  /** What is expected. */
  description: string
  /** Points as typed. */
  points: string
}

const emptyDraft = (): Draft => ({ name: '', description: '', points: '5' })

/** Shows an assignment's rubric, and lets the instructor add one when the assignment has none. */
export function RubricSection({ token, assignmentId, canEdit }: Props) {
  const [rubric, setRubric] = useState<Rubric | null | undefined>(undefined)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [drafts, setDrafts] = useState<Draft[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    let cancelled = false
    getRubric(token, assignmentId)
      .then((loaded) => { if (!cancelled) setRubric(loaded ?? null) })
      .catch((err: unknown) => { if (!cancelled) setLoadError(errorMessage(err, 'Unable to load the rubric.')) })
    return () => { cancelled = true }
  }, [token, assignmentId])

  const updateDraft = (index: number, change: Partial<Draft>) =>
    setDrafts((current) => current && current.map((d, i) => (i === index ? { ...d, ...change } : d)))

  async function handleSave(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!drafts) return
    setError(null)
    setSaving(true)
    const criteria: RubricCriteriaInput[] = drafts.map((d) => ({
      name: d.name.trim(),
      description: d.description.trim() || undefined,
      pointsWorth: Number(d.points),
    }))
    try {
      setRubric(await createRubric(token, assignmentId, criteria))
      setDrafts(null)
    } catch (err) {
      setError(errorMessage(err, 'Unable to save the rubric.'))
    } finally {
      setSaving(false)
    }
  }

  if (loadError) return <p className="error" role="alert">{loadError}</p>
  if (rubric === undefined) return null
  if (rubric === null && !canEdit) return null

  return (
    <div className="card">
      <div className="page-header">
        <h2>Rubric{rubric ? ` (${rubric.pointsTotal} points)` : ''}</h2>
        {rubric === null && !drafts && (
          <button type="button" onClick={() => setDrafts([emptyDraft()])}>Add Rubric</button>
        )}
      </div>

      {rubric && (
        <ul className="rubric-list">
          {rubric.criteria.map((c) => (
            <li key={c.id}>
              <span className="rubric-name">{c.name}</span>
              <span className="muted">{c.description}</span>
              <span className="rubric-points">{c.pointsWorth} pts</span>
            </li>
          ))}
        </ul>
      )}

      {rubric === null && !drafts && <p className="muted">This assignment has no rubric yet. A rubric is needed to grade submissions.</p>}

      {drafts && (
        <form className="stack rubric-form" onSubmit={handleSave}>
          {drafts.map((draft, index) => (
            <fieldset key={index} className="rubric-draft">
              <legend>Criteria {index + 1}</legend>
              <div className="row">
                <label>
                  Name
                  <input value={draft.name} maxLength={200} required onChange={(e) => updateDraft(index, { name: e.target.value })} />
                </label>
                <label className="rubric-points-field">
                  Points
                  <input type="number" min={1} max={1000} step={1} required value={draft.points} onChange={(e) => updateDraft(index, { points: e.target.value })} />
                </label>
              </div>
              <label>
                Description (optional)
                <input value={draft.description} onChange={(e) => updateDraft(index, { description: e.target.value })} />
              </label>
              {drafts.length > 1 && (
                <button type="button" className="button-plain" onClick={() => setDrafts(drafts.filter((_, i) => i !== index))}>
                  Remove criteria
                </button>
              )}
            </fieldset>
          ))}
          {error && <p className="error" role="alert">{error}</p>}
          <div className="button-row">
            <button type="button" className="button-plain" onClick={() => setDrafts([...drafts, emptyDraft()])}>Add criteria</button>
            <button type="submit" disabled={saving}>Save rubric</button>
            <button type="button" className="button-plain" onClick={() => { setDrafts(null); setError(null) }}>Cancel</button>
          </div>
        </form>
      )}
    </div>
  )
}
