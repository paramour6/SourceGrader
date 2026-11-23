import { useEffect, useState } from 'react'
import { NavLink, Outlet, useNavigate, useParams } from 'react-router-dom'
import { deleteAssignment, getCourseAssignments } from '../api/assignments'
import { ApiError, errorMessage } from '../api/client'
import { deleteCourse, getCourse, getCourseStudents, leaveCourse } from '../api/courses'
import { getMySubmissions } from '../api/submissions'
import { useAuth } from '../auth/useAuth'
import { CreateAssignmentForm } from '../components/CreateAssignmentForm'
import type { Assignment, Course, Submission, User } from '../types'
import type { CourseContext } from './courseContext'

/** Validates the course id from the route and renders the course view. */
export function CoursePage() {
  const { courseId } = useParams()
  const id = Number(courseId)

  // Keyed so that all state resets when navigating between courses.
  return Number.isInteger(id) ? <CourseView key={id} courseId={id} /> : <p className="error">Invalid course.</p>
}

/** Course layout with the assignments panel, course actions, and the nested assignment route. */
function CourseView({ courseId }: { courseId: number }) {
  const { token, user, logout } = useAuth()
  const navigate = useNavigate()
  const { assignmentId } = useParams()

  const [course, setCourse] = useState<Course | null>(null)
  const [assignments, setAssignments] = useState<Assignment[]>([])
  const [students, setStudents] = useState<User[]>([])
  const [submissions, setSubmissions] = useState<Submission[]>([])
  const [loadError, setLoadError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [addingAssignment, setAddingAssignment] = useState(false)

  const isInstructor = user?.role === 'Instructor'
  const submittedIds = new Set(submissions.map((s) => s.assignmentId))

  useEffect(() => {
    if (!token) return
    let cancelled = false
    Promise.all([
      getCourse(token, courseId),
      getCourseAssignments(token, courseId),
      isInstructor ? getCourseStudents(token, courseId) : Promise.resolve([] as User[]),
            isInstructor ? Promise.resolve([] as Submission[]) : getMySubmissions(token, courseId),
    ])
            .then(([loadedCourse, loadedAssignments, loadedStudents, loadedSubmissions]) => {
        if (cancelled) return
        setCourse(loadedCourse)
        setAssignments(loadedAssignments)
        setStudents(loadedStudents)
        setSubmissions(loadedSubmissions)
      })
      .catch((err: unknown) => {
        if (cancelled) return
        if (err instanceof ApiError && err.status === 401) logout('Your session ended. Please log in again.')
        else setLoadError(errorMessage(err, 'Unable to load the course.'))
      })
    return () => { cancelled = true }
  }, [token, courseId, isInstructor, logout])

  if (loadError) return <p className="error" role="alert">{loadError}</p>
  if (!course || !token) return <p>Loading…</p>

  async function runAction(action: () => Promise<void>, failure: string) {
    setActionError(null)
    try {
      await action()
    } catch (err) {
      setActionError(errorMessage(err, failure))
    }
  }

  const handleDeleteCourse = () => {
    if (!window.confirm(`Delete "${course.name}"? This cannot be undone.`)) return
    return runAction(async () => {
      await deleteCourse(token, course.id)
      navigate('/')
    }, 'Unable to delete the course.')
  }

  const handleLeaveCourse = () => {
    if (!window.confirm(`Leave "${course.name}"?`)) return
    return runAction(async () => {
      await leaveCourse(token, course.id)
      navigate('/')
    }, 'Unable to leave the course.')
  }

  const handleDeleteAssignment = (assignment: Assignment) => {
    if (!window.confirm(`Delete assignment "${assignment.name}"?`)) return
    return runAction(async () => {
      await deleteAssignment(token, assignment.id)
      setAssignments((current) => current.filter((a) => a.id !== assignment.id))
    }, 'Unable to delete the assignment.')
  }

  const context: CourseContext = {
    course,
    assignments,
    submissions,
    onSubmitted: (submission) =>
      setSubmissions((current) => [...current.filter((s) => s.assignmentId !== submission.assignmentId), submission]),
  }

  return (
    <div className="course-layout">
      <aside className="assignment-panel">
        <h2>Assignments</h2>
        {assignments.length === 0 ? (
          <p className="muted">No assignments yet.</p>
        ) : (
          <ul className="assignment-list">
            {assignments.map((assignment) => (
              <li key={assignment.id}>
                <NavLink to={`assignments/${assignment.id}`} className="assignment-item">
                  <span className="assignment-name">{assignment.name}</span>
                  <span className="muted">Due {new Date(assignment.endDate).toLocaleString()}</span>
                  {!isInstructor && (
                    submittedIds.has(assignment.id)
                      ? <span className="status-badge status-submitted">Submitted</span>
                      : <span className="status-badge status-pending">Not submitted</span>
                  )}
                </NavLink>
                {isInstructor && (
                  <button type="button" className="button-icon" aria-label={`Delete ${assignment.name}`} title="Delete assignment" onClick={() => handleDeleteAssignment(assignment)}>
                    ×
                  </button>
                )}
              </li>
            ))}
          </ul>
        )}
        {isInstructor && !addingAssignment && (
          <button type="button" onClick={() => setAddingAssignment(true)}>Add assignment</button>
        )}
      </aside>

      <section className="stack course-main">
        {addingAssignment && (
          <CreateAssignmentForm
            token={token}
            courseId={course.id}
            onCancel={() => setAddingAssignment(false)}
            onCreated={(assignment) => {
              setAssignments((current) => [...current, assignment])
              setAddingAssignment(false)
            }}
          />
        )}

        {actionError && <p className="error" role="alert">{actionError}</p>}

        {assignmentId ? <Outlet context={context} /> : <>
        <div className="card">
          <h1>{course.name}</h1>
          {course.department && <p className="muted">{course.department}</p>}
          <p>{course.description || <span className="muted">No description.</span>}</p>
          <p className="muted">Instructor: {course.instructorName}</p>
          {course.code && <p>Join code: <span className="code-badge">{course.code}</span></p>}
          <div className="button-row">
            {isInstructor
              ? <button type="button" className="button-danger" onClick={handleDeleteCourse}>Delete course</button>
              : <button type="button" className="button-danger" onClick={handleLeaveCourse}>Leave course</button>}
          </div>
        </div>

        {isInstructor && (
          <div className="card">
            <h2>Students ({students.length})</h2>
            {students.length === 0 ? (
              <p className="muted">No students have joined yet. Share the join code above.</p>
            ) : (
              <ul className="roster">
                {students.map((student) => (
                  <li key={student.id}>
                    {student.lastName}, {student.firstName} <span className="muted">({student.username}, {student.emailAddress})</span>
                  </li>
                ))}
              </ul>
            )}
          </div>
        )}
        </>}
      </section>
    </div>
  )
}
