import { useState, type SubmitEvent } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/useAuth'

/** Router state that may be passed to the login page. */
interface LoginLocationState {
  /** Notice to display, such as after registering. */
  message?: string
  /** Path to return to after logging in. */
  from?: string
}

/** Login form that redirects away once the user is authenticated. */
export function LoginPage() {
  const { login, isAuthenticated, logoutMessage } = useAuth()
  const location = useLocation()

  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const state = (location.state ?? {}) as LoginLocationState

  if (isAuthenticated) return <Navigate to={logoutMessage ? (state.from ?? '/') : '/'} replace />

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      // The isAuthenticated redirect above then moves the user on.
      await login(username, password)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Login failed.')
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <form className="card" onSubmit={handleSubmit}>
        <h1>Log in</h1>
        {(state.message ?? logoutMessage) && <p className="notice">{state.message ?? logoutMessage}</p>}
        {error && <p className="error" role="alert">{error}</p>}

        <label>
          Username or email
          <input value={username} onChange={(e) => setUsername(e.target.value)} autoComplete="username" required autoFocus />
        </label>
        <label>
          Password
          <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" required />
        </label>

        <button type="submit" disabled={submitting}>{submitting ? 'Logging in…' : 'Log in'}</button>
        <p className="form-footer">
          No account? <Link to="/register">Create one</Link>
        </p>
      </form>
    </div>
  )
}
