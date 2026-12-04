import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthProvider'
import { RequireAuth } from './auth/RequireAuth'
import { Layout } from './components/Layout'
import { HomePage } from './pages/HomePage'
import { AssignmentPage } from './pages/AssignmentPage'
import { CoursePage } from './pages/CoursePage'
import { GradePage } from './pages/GradePage'
import { JoinCoursePage } from './pages/JoinCoursePage'
import { MessagesPage } from './pages/MessagesPage'
import { LoginPage } from './pages/LoginPage'
import { ProfilePage } from './pages/ProfilePage'
import { RegisterPage } from './pages/RegisterPage'
import { SubmissionPage } from './pages/SubmissionPage'

// Root component that defines the routes and wraps them in the router and auth provider.
export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />

          <Route element={<RequireAuth />}>
            <Route element={<Layout />}>
              <Route index element={<HomePage />} />
              <Route path="messages" element={<MessagesPage />} />
              <Route path="messages/:userId" element={<MessagesPage />} />
              <Route path="profile" element={<ProfilePage />} />
              <Route path="courses/:courseId" element={<CoursePage />}>
                <Route path="assignments/:assignmentId" element={<AssignmentPage />} />
              </Route>
              <Route element={<RequireAuth roles={['Student']} />}>
                <Route path="join" element={<JoinCoursePage />} />
              </Route>
              <Route path="submissions/:submissionId" element={<SubmissionPage />} />
              <Route element={<RequireAuth roles={['Instructor']} />}>
                <Route path="submissions/:submissionId/grade" element={<GradePage />} />
              </Route>
            </Route>
          </Route>

          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}
