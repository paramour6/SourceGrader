/** Role that determines what a user can see and do. */
export type UserRole = 'Student' | 'Instructor'

/** A registered user as returned by the API. */
export interface User {
  /** Unique user id. */
  id: number
  /** The user's given name. */
  firstName: string
  /** The user's family name. */
  lastName: string
  /** Unique login name. */
  username: string
  /** The user's email address. */
  emailAddress: string
  /** Whether the user is a student or an instructor. */
  role: UserRole
  /** Department of an instructor, null for students. */
  department: string | null
  /** Major of a student, null for instructors. */
  major: string | null
}

/** Response returned after a successful login. */
export interface LoginResponse {
  /** JWT used to authenticate later requests. */
  token: string
  /** UTC timestamp (ISO 8601) at which the token expires. */
  expiresAtUtc: string
  /** The logged in user. */
  user: User
}

/** Payload for creating a new account. */
export interface RegisterRequest {
  /** The user's given name. */
  firstName: string
  /** The user's family name. */
  lastName: string
  /** Unique login name. */
  username: string
  /** The user's email address. */
  emailAddress: string
  /** Plain-text password to hash on the server. */
  password: string
  /** Role to register the account with. */
  role: UserRole
  /** Department, for instructors. */
  department?: string
  /** Major, for students. */
  major?: string
}

/** Payload for updating the current user's profile. */
export interface UpdateProfileRequest {
  /** The user's given name. */
  firstName: string
  /** The user's family name. */
  lastName: string
  /** Unique login name. */
  username: string
  /** The user's email address. */
  emailAddress: string
  /** Department, for instructors. */
  department?: string
  /** Major, for students. */
  major?: string
}

/** Payload for changing the current user's password. */
export interface ChangePasswordRequest {
  /** The password currently in use. */
  currentPassword: string
  /** The password to switch to. */
  newPassword: string
}

/** A course as returned by the API. */
export interface Course {
  /** Unique course id. */
  id: number
  /** Course title. */
  name: string
  /** Course description. */
  description: string
  /** Department the course belongs to, if any. */
  department: string | null
  /** Display name of the owning instructor. */
  instructorName: string
  /** Join code, only present for the owning instructor. */
  code: string | null
}

/** Payload for creating a course. */
export interface CreateCourseRequest {
  /** Course title. */
  name: string
  /** Course description. */
  description?: string
  /** Department the course belongs to. */
  department?: string
}

/** An assignment belonging to a course. */
export interface Assignment {
  /** Unique assignment id. */
  id: number
  /** Id of the course the assignment belongs to. */
  courseId: number
  /** Assignment title. */
  name: string
  /** Assignment description. */
  description: string
  /** When the assignment opens (ISO 8601, UTC). */
  startDate: string
  /** When submissions close (ISO 8601, UTC). */
  endDate: string
}

/** Payload for creating an assignment. */
export interface CreateAssignmentRequest {
  /** Assignment title. */
  name: string
  /** Assignment description. */
  description?: string
  /** When the assignment opens (ISO 8601, UTC). */
  startDate: string
  /** When submissions close (ISO 8601, UTC). */
  endDate: string
}


// Where a student's work on an assignment stands.
export type SubmissionStatus = 'NotSubmitted' | 'Submitted' | 'Graded'

// A student's submission for an assignment.
export interface Submission {
  // Unique submission id.
  id: number
  // Id of the assignment submitted to.
  assignmentId: number
  // When the submission was made (ISO 8601, UTC).
  date: string
  // Optional notes from the student.
  notes: string | null
  // Submitted until the instructor grades it, then Graded.
  status: SubmissionStatus
  // Number of uploaded files.
  fileCount: number
  // Combined size of the uploaded files in bytes.
  totalSizeBytes: number
  // Points received once graded.
  pointsReceived: number | null
}

// One student in an assignment's roster, as shown to the instructor.
export interface RosterEntry {
  // Id of the student.
  studentId: number
  // Display name of the student.
  studentName: string
  // Id of the student's submission, null when nothing was submitted.
  submissionId: number | null
  // When the student submitted (ISO 8601, UTC).
  submittedAt: string | null
  // Combined size of the submitted files in bytes.
  totalSizeBytes: number
  // Whether the student has not submitted, submitted, or been graded.
  status: SubmissionStatus
  // Points received once graded.
  pointsReceived: number | null
}

// A source code file of a submission.
export interface SubmissionFile {
  // Unique file id.
  id: number
  // Path relative to the submission root, using forward slashes.
  path: string
  // Size in bytes.
  sizeBytes: number
  // Identifier that feedback uses to refer to the file.
  fileUrl: string
}

// A comment on a file; lines and columns are 1-based and null when not line- or character-specific.
export interface Feedback {
  // Unique feedback id.
  id: number
  // The commented file (SubmissionFile.fileUrl).
  fileUrl: string
  // First commented line.
  lineStart: number | null
  // Last commented line.
  lineEnd: number | null
  // First commented character of a single line.
  columnStart: number | null
  // Last commented character (inclusive) of a single line.
  columnEnd: number | null
  // The comment.
  message: string
  // Whether a student wrote it.
  fromStudent: boolean
}

// Payload for leaving feedback on a file.
export interface CreateFeedbackRequest {
  // The commented file (SubmissionFile.fileUrl).
  fileUrl: string
  // First commented line.
  lineStart: number
  // Last commented line.
  lineEnd: number
  // First commented character of the line, for character feedback.
  columnStart?: number
  // Last commented character (inclusive), for character feedback.
  columnEnd?: number
  // The comment.
  message: string
}

// The points received for one rubric criteria.
export interface GradedCriteria {
  // The rubric criteria that was scored.
  rubricCriteriaId: number
  // Criteria name.
  name: string
  // Criteria description.
  description: string | null
  // Points the criteria is worth.
  pointsWorth: number
  // Points the student received.
  pointsReceived: number
  // Optional comment on the score.
  message: string | null
}

// The grade of a submission.
export interface Grade {
  // When it was graded (ISO 8601, UTC).
  date: string
  // Total points received.
  totalPointsReceived: number
  // Total points available.
  totalPointsPossible: number
  // Score per criteria.
  criteria: GradedCriteria[]
}

// A submission with its files, grade, and feedback.
export interface SubmissionDetail {
  // Unique submission id.
  id: number
  // Id of the assignment.
  assignmentId: number
  // Name of the assignment.
  assignmentName: string
  // Id of the course.
  courseId: number
  // Id of the student.
  studentId: number
  // Display name of the student.
  studentName: string
  // When the submission was made (ISO 8601, UTC).
  date: string
  // Optional notes from the student.
  notes: string | null
  // Submitted or Graded.
  status: SubmissionStatus
  // Combined size of the files in bytes.
  totalSizeBytes: number
  // The uploaded files.
  files: SubmissionFile[]
  // The grade, once graded.
  grade: Grade | null
  // Comments left by the instructor (students only see them once graded).
  feedback: Feedback[]
}

// One criteria of an assignment's rubric.
export interface RubricCriteria {
  // Unique criteria id.
  id: number
  // Criteria name.
  name: string
  // What is expected.
  description: string | null
  // Points the criteria is worth.
  pointsWorth: number
}

// An assignment's rubric.
export interface Rubric {
  // Unique rubric id.
  id: number
  // Sum of the criteria points.
  pointsTotal: number
  // The criteria.
  criteria: RubricCriteria[]
}

// A criteria in a request to create a rubric.
export interface RubricCriteriaInput {
  // Criteria name.
  name: string
  // What is expected.
  description?: string
  // Points the criteria is worth.
  pointsWorth: number
}

// The points awarded for one rubric criteria.
export interface CriteriaScoreInput {
  // The rubric criteria being scored.
  rubricCriteriaId: number
  // Points awarded.
  pointsReceived: number
  // Optional comment on the score.
  message?: string
}
// A person the user may message.
export interface Contact {
  // Unique user id.
  id: number
  // Display name.
  name: string
  // Whether the person is a student or an instructor.
  role: UserRole
}

// A plain-text message between two users.
export interface Message {
  // Unique message id; later messages have higher ids.
  id: number
  // Id of the sender.
  senderId: number
  // Display name of the sender.
  senderName: string
  // Id of the recipient.
  recipientId: number
  // Display name of the recipient.
  recipientName: string
  // When the message was sent (ISO 8601, UTC).
  sentAt: string
  // Whether the recipient has opened the conversation since.
  isRead: boolean
  // The message text.
  text: string
}

// A conversation with another user and its latest message.
export interface Conversation {
  // The other person.
  with: Contact
  // The most recent message.
  lastMessage: Message
}