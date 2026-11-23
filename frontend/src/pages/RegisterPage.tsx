import { useState, type SubmitEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import { register } from '../api/auth'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/useAuth'
import type { UserRole } from '../types'

/** Registration form for new students and instructors. */
export function RegisterPage() {
  const { isAuthenticated } = useAuth()
  const navigate = useNavigate()

  const [role, setRole] = useState<UserRole>('Student')
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [username, setUsername] = useState('')
  const [emailAddress, setEmailAddress] = useState('')
  const [department, setDepartment] = useState('')
  const [major, setMajor] = useState('')
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  if (isAuthenticated) return <Navigate to="/" replace />

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)

    if (password !== confirmPassword) {
      setError('Passwords do not match.')
      return
    }

    setSubmitting(true)
    try {
      await register({
        firstName,
        lastName,
        username,
        emailAddress,
        password,
        role,
        department: role === 'Instructor' ? department : undefined,
        major: role === 'Student' ? major : undefined,
      })
      navigate('/login', { replace: true, state: { message: 'Account created. Please log in.' } })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Registration failed.')
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <form className="card" onSubmit={handleSubmit}>
        <h1>Create account</h1>
        {error && <p className="error" role="alert">{error}</p>}

        <fieldset className="role-picker">
          <legend>I am a</legend>
          {(['Student', 'Instructor'] as const).map((value) => (
            <label key={value} className="inline">
              <input type="radio" name="role" value={value} checked={role === value} onChange={() => setRole(value)} />
              {value}
            </label>
          ))}
        </fieldset>

        <div className="row">
          <label>
            First name
            <input value={firstName} onChange={(e) => setFirstName(e.target.value)} maxLength={100} required />
          </label>
          <label>
            Last name
            <input value={lastName} onChange={(e) => setLastName(e.target.value)} maxLength={100} required />
          </label>
        </div>
        <label>
          Username
          <input value={username} onChange={(e) => setUsername(e.target.value)} autoComplete="username" maxLength={100} required />
        </label>
        <label>
          Email address
          <input type="email" value={emailAddress} onChange={(e) => setEmailAddress(e.target.value)} autoComplete="email" maxLength={256} required />
        </label>

        {role === 'Instructor' ? (
          <label>
            Department (optional)
            <input value={department} onChange={(e) => setDepartment(e.target.value)} maxLength={200} />
          </label>
        ) : (
          <label>
            Major (optional)
            <input value={major} onChange={(e) => setMajor(e.target.value)} maxLength={200} />
          </label>
        )}

        <label>
          Password
          <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="new-password" minLength={8} maxLength={128} required />
        </label>
        <label>
          Confirm password
          <input type="password" value={confirmPassword} onChange={(e) => setConfirmPassword(e.target.value)} autoComplete="new-password" required />
        </label>

        <button type="submit" disabled={submitting}>{submitting ? 'Creating account…' : 'Create account'}</button>
        <p className="form-footer">
          Already have an account? <Link to="/login">Log in</Link>
        </p>
      </form>
    </div>
  )
}
