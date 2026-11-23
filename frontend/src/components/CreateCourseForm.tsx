import { useState, type SubmitEvent } from 'react'
import { createCourse } from '../api/courses'
import { errorMessage } from '../api/client'
import type { Course } from '../types'

/** Props for CreateCourseForm. */
interface Props {
  /** JWT of the logged in instructor. */
  token: string
  /** Called with the new course once it is created. */
  onCreated: (course: Course) => void
  /** Called when the user dismisses the form. */
  onCancel: () => void
}

/** Form for an instructor to create a course. */
export function CreateCourseForm({ token, onCreated, onCancel }: Props) {
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [department, setDepartment] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      onCreated(await createCourse(token, { name, description, department }))
    } catch (err) {
      setError(errorMessage(err, 'Unable to create the course.'))
      setSubmitting(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit}>
      <h2>New course</h2>
      <p className="muted">A join code is generated for you once the course is created.</p>
      {error && <p className="error" role="alert">{error}</p>}

      <label>
        Course name
        <input value={name} onChange={(e) => setName(e.target.value)} maxLength={200} required autoFocus />
      </label>
      <label>
        Description
        <textarea value={description} onChange={(e) => setDescription(e.target.value)} rows={3} />
      </label>
      <label>
        Department (optional)
        <input value={department} onChange={(e) => setDepartment(e.target.value)} maxLength={200} />
      </label>

      <div className="button-row">
        <button type="submit" disabled={submitting}>{submitting ? 'Creating…' : 'Create course'}</button>
        <button type="button" className="button-plain" onClick={onCancel}>Cancel</button>
      </div>
    </form>
  )
}
