import type { Grade } from '../types'

/** The points received per rubric criteria and in total. */
export function GradeSummary({ grade }: { grade: Grade }) {
  return (
    <div className="card">
      <div className="page-header">
        <h2>Grade</h2>
        <span className="score">{grade.totalPointsReceived} / {grade.totalPointsPossible}</span>
      </div>
      <ul className="rubric-list">
        {grade.criteria.map((c) => (
          <li key={c.rubricCriteriaId}>
            <span className="rubric-name">{c.name}</span>
            <span className="muted">{c.message ?? c.description}</span>
            <span className="rubric-points">{c.pointsReceived} / {c.pointsWorth}</span>
          </li>
        ))}
      </ul>
      <p className="muted">Graded {new Date(grade.date).toLocaleString()}</p>
    </div>
  )
}
