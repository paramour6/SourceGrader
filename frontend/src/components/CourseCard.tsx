import { Link } from 'react-router-dom'
import type { Course } from '../types'

/** Card linking to a course, shown in the home page grid. */
export function CourseCard({ course }: { course: Course }) {
  return (
    <Link to={`/courses/${course.id}`} className="course-card">
      <h2>{course.name}</h2>
      {course.department && <span className="muted">{course.department}</span>}
      {course.description && <p className="course-card-description">{course.description}</p>}
      <span className="muted">Instructor: {course.instructorName}</span>
      {course.code && <span className="code-badge">Join code: {course.code}</span>}
    </Link>
  )
}
