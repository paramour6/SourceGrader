import { useState, type SubmitEvent } from 'react'
import { createAssignment } from '../api/assignments'
import { errorMessage } from '../api/client'
import type { Assignment } from '../types'

/** Props for CreateAssignmentForm. */
interface Props {
  /** JWT of the logged in instructor. */
  token: string
  /** Id of the course to add the assignment to. */
  courseId: number
  /** Called with the new assignment once it is created. */
  onCreated: (assignment: Assignment) => void
  /** Called when the user dismisses the form. */
  onCancel: () => void
}

// Formats a date in the user's local time.
function toLocalInput(date: Date) {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
  return local.toISOString().slice(0, 16)
}

/** Form for an instructor to add an assignment to a course. */
export function CreateAssignmentForm({ token, courseId, onCreated, onCancel }: Props) {
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [startDate, setStartDate] = useState(() => toLocalInput(new Date()))
  const [endDate, setEndDate] = useState(() => toLocalInput(new Date(Date.now() + 7 * 24 * 60 * 60 * 1000)))
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      onCreated(await createAssignment(token, courseId, {
        name,
        description,
        // datetime-local values are local time. Send them as UTC instants.
        startDate: new Date(startDate).toISOString(),
        endDate: new Date(endDate).toISOString(),
      }))
    } catch (err) {
      setError(errorMessage(err, 'Unable to create the assignment.'))
      setSubmitting(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit}>
      <h2>New assignment</h2>
      {error && <p className="error" role="alert">{error}</p>}

      <label>
        Name
        <input value={name} onChange={(e) => setName(e.target.value)} maxLength={200} required autoFocus />
      </label>
      <label>
        Description
        <textarea value={description} onChange={(e) => setDescription(e.target.value)} rows={3} />
      </label>
      <div className="row">
        <label>
          Start date
          <input type="datetime-local" value={startDate} onChange={(e) => setStartDate(e.target.value)} required />
        </label>
        <label>
          End date
          <input type="datetime-local" value={endDate} onChange={(e) => setEndDate(e.target.value)} required />
        </label>
      </div>

      <div className="button-row">
        <button type="submit" disabled={submitting}>{submitting ? 'Adding…' : 'Add assignment'}</button>
        <button type="button" className="button-plain" onClick={onCancel}>Cancel</button>
      </div>
    </form>
  )
}
