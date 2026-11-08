import { Link, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

export function Layout() {
  const { user, logout } = useAuth()

  return (
    <>
      <nav className="navbar">
        <span className="navbar-brand">SourceGrader</span>
        <div className="navbar-links">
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
