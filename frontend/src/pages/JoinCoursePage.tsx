import { useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '../api/client'
import { joinCourse } from '../api/courses'
import { useAuth } from '../auth/useAuth'

/** Form for a student to join a course with its code. */
export function JoinCoursePage() {
  const { token } = useAuth()
  const navigate = useNavigate()

  const [code, setCode] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!token) return
    setError(null)
    setSubmitting(true)
    try {
      await joinCourse(token, code)
      navigate('/')
    } catch (err) {
      setError(errorMessage(err, 'Unable to join the course.'))
      setSubmitting(false)
    }
  }

  return (
    <form className="card narrow" onSubmit={handleSubmit}>
      <h1>Join a course</h1>
      <p className="muted">Enter the course code your instructor gave you.</p>
      {error && <p className="error" role="alert">{error}</p>}

      <label>
        Course code
        <input value={code} onChange={(e) => setCode(e.target.value)} maxLength={50} autoComplete="off" required autoFocus />
      </label>

      <button type="submit" disabled={submitting}>{submitting ? 'Joining…' : 'Join course'}</button>
    </form>
  )
}
