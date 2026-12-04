import { Link, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

// Top navigation bar with the page outlet beneath it.
export function Layout() {
  const { user, logout } = useAuth()

  return (
    <>
      <nav className="navbar">
        <Link to="/" className="navbar-brand">SourceGrader</Link>
        <div className="navbar-links">
          <Link to="/">Courses</Link>
          {user?.role === 'Student' && <Link to="/join">Join Course</Link>}
          <Link to="/messages">Messages</Link>
          <Link to="/profile">Profile</Link>
        </div>
        <div className="navbar-user">
          <span>{user?.username}</span>
          <button type="button" className="button-secondary" onClick={() => logout()}>
            Log out
          </button>
        </div>
      </nav>
      <main className="page">
        <Outlet />
      </main>
    </>
  )
}
