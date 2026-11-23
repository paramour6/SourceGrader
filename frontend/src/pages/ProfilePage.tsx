import { useEffect, useState, type SubmitEvent } from 'react'
import { ApiError } from '../api/client'
import { changePassword, getCurrentUser, updateProfile } from '../api/users'
import { useAuth } from '../auth/useAuth'
import type { User } from '../types'

/** Profile page where the user edits account details or changes their password. */
export function ProfilePage() {
  const { token, logout } = useAuth()

  const [profile, setProfile] = useState<User | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)

  useEffect(() => {
    if (!token) return
    let cancelled = false
    getCurrentUser(token)
      .then((user) => { if (!cancelled) setProfile(user) })
      .catch((err: unknown) => {
        if (cancelled) return
        // The token is rejected (expired, or the account was removed): start over.
        if (err instanceof ApiError && (err.status === 401 || err.status === 404)) logout('Your session ended. Please log in again.')
        else setLoadError(err instanceof ApiError ? err.message : 'Unable to load your profile.')
      })
    return () => { cancelled = true }
  }, [token, logout])

  if (loadError) return <p className="error" role="alert">{loadError}</p>
  if (!profile || !token) return <p>Loading…</p>

  // Tokens carry the old username/email, so sign out and make the user log in again after any account change.
  return (
    <div className="stack narrow">
      <h1>Profile</h1>
      <ProfileForm
        user={profile}
        onSubmit={async (values) => {
          await updateProfile(token, values)
          logout('Profile updated. Please log in again.')
        }}
      />
      <PasswordForm
        onSubmit={async (currentPassword, newPassword) => {
          await changePassword(token, { currentPassword, newPassword })
          logout('Password changed. Please log in again.')
        }}
      />
    </div>
  )
}

/** Message to show for a failed request on this page. */
function errorMessage(err: unknown) {
  return err instanceof ApiError ? err.message : 'Something went wrong.'
}

/** Form for editing the user's account details. */
function ProfileForm({ user, onSubmit }: {
  user: User
  onSubmit: (values: { firstName: string; lastName: string; username: string; emailAddress: string; department?: string; major?: string }) => Promise<void>
}) {
  const [firstName, setFirstName] = useState(user.firstName)
  const [lastName, setLastName] = useState(user.lastName)
  const [username, setUsername] = useState(user.username)
  const [emailAddress, setEmailAddress] = useState(user.emailAddress)
  const [department, setDepartment] = useState(user.department ?? '')
  const [major, setMajor] = useState(user.major ?? '')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      await onSubmit({
        firstName,
        lastName,
        username,
        emailAddress,
        department: user.role === 'Instructor' ? department : undefined,
        major: user.role === 'Student' ? major : undefined,
      })
    } catch (err) {
      setError(errorMessage(err))
      setSubmitting(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit}>
      <h2>Account details</h2>
      <p className="muted">Role: {user.role}. You will be logged out after saving.</p>
      {error && <p className="error" role="alert">{error}</p>}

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
        <input value={username} onChange={(e) => setUsername(e.target.value)} maxLength={100} required />
      </label>
      <label>
        Email address
        <input type="email" value={emailAddress} onChange={(e) => setEmailAddress(e.target.value)} maxLength={256} required />
      </label>
      {user.role === 'Instructor' ? (
        <label>
          Department
          <input value={department} onChange={(e) => setDepartment(e.target.value)} maxLength={200} />
        </label>
      ) : (
        <label>
          Major
          <input value={major} onChange={(e) => setMajor(e.target.value)} maxLength={200} />
        </label>
      )}

      <button type="submit" disabled={submitting}>{submitting ? 'Saving…' : 'Save changes'}</button>
    </form>
  )
}

/** Form for changing the user's password. */
function PasswordForm({ onSubmit }: { onSubmit: (currentPassword: string, newPassword: string) => Promise<void> }) {
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)

    if (newPassword !== confirmPassword) {
      setError('New passwords do not match.')
      return
    }

    setSubmitting(true)
    try {
      await onSubmit(currentPassword, newPassword)
    } catch (err) {
      setError(errorMessage(err))
      setSubmitting(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit}>
      <h2>Change password</h2>
      <p className="muted">You will be logged out after changing your password.</p>
      {error && <p className="error" role="alert">{error}</p>}

      <label>
        Current password
        <input type="password" value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} autoComplete="current-password" required />
      </label>
      <label>
        New password
        <input type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} autoComplete="new-password" minLength={8} maxLength={128} required />
      </label>
      <label>
        Confirm new password
        <input type="password" value={confirmPassword} onChange={(e) => setConfirmPassword(e.target.value)} autoComplete="new-password" required />
      </label>

      <button type="submit" disabled={submitting}>{submitting ? 'Changing…' : 'Change password'}</button>
    </form>
  )
}
