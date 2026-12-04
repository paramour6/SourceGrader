import type { SubmissionStatus } from '../types'

const LABELS: Record<SubmissionStatus, string> = {
  NotSubmitted: 'Not submitted',
  Submitted: 'Submitted',
  Graded: 'Graded',
}

const CLASSES: Record<SubmissionStatus, string> = {
  NotSubmitted: 'status-pending',
  Submitted: 'status-submitted',
  Graded: 'status-graded',
}

/** Pill showing whether a student's work is not submitted, submitted, or graded. */
export function StatusBadge({ status }: { status: SubmissionStatus }) {
  return <span className={`status-badge ${CLASSES[status]}`}>{LABELS[status]}</span>
}
