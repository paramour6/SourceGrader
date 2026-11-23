import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { ApiError, errorMessage } from '../api/client'
import { getMyCourses } from '../api/courses'
import { useAuth } from '../auth/useAuth'
import { CourseCard } from '../components/CourseCard'
import { CreateCourseForm } from '../components/CreateCourseForm'
import type { Course } from '../types'

/** Home page listing the user's courses, with course creation for instructors. */
export function HomePage() {
  const { token, user, logout } = useAuth()

  const [courses, setCourses] = useState<Course[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [creating, setCreating] = useState(false)

  const isInstructor = user?.role === 'Instructor'

  useEffect(() => {
    if (!token) return
    let cancelled = false
    getMyCourses(token)
      .then((result) => { if (!cancelled) setCourses(result) })
      .catch((err: unknown) => {
        if (cancelled) return
        if (err instanceof ApiError && err.status === 401) logout('Your session ended. Please log in again.')
        else setError(errorMessage(err, 'Unable to load your courses.'))
      })
    return () => { cancelled = true }
  }, [token, logout])

  if (!token) return null

  return (
    <div className="stack">
      <div className="page-header">
        <h1>My courses</h1>
        {isInstructor && !creating && <button type="button" onClick={() => setCreating(true)}>New course</button>}
      </div>

      {creating && (
        <CreateCourseForm
          token={token}
          onCancel={() => setCreating(false)}
          onCreated={(course) => {
            setCourses((current) => [...(current ?? []), course].sort((a, b) => a.name.localeCompare(b.name)))
            setCreating(false)
          }}
        />
      )}

      {error && <p className="error" role="alert">{error}</p>}
      {!error && courses === null && <p>Loading…</p>}

      {courses?.length === 0 && !creating && (
        <p className="muted">
          {isInstructor
            ? 'You have not created any courses yet.'
            : <>You have not joined any courses yet. <Link to="/join">Join a course</Link> with the code from your instructor.</>}
        </p>
      )}

      {courses && courses.length > 0 && (
        <div className="course-grid">
          {courses.map((course) => <CourseCard key={course.id} course={course} />)}
        </div>
      )}
    </div>
  )
}
