using SourceGrader.Api.Services.Uploads;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// A student of a course together with their submission for an assignment, if they made one.
/// </summary>
public record SubmissionRosterEntry(User Student, Submission? Submission);

/// <summary>
/// Business operations for student submissions.
/// </summary>
public interface ISubmissionService
{
    /// <summary>
    /// Gets a submission by id, or null if it does not exist.
    /// </summary>
    Task<Submission?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a student's submission for an assignment, or null if there is none.
    /// </summary>
    Task<Submission?> GetForStudentAsync(int studentId, int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all submissions made by a student.
    /// </summary>
    Task<IReadOnlyList<Submission>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets every student enrolled in the assignment's course with their submission, if any.
    /// Only the course's instructor may do this.
    /// </summary>
    Task<IReadOnlyList<SubmissionRosterEntry>> GetRosterAsync(int instructorId, int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a submission with its files, grade, and feedback. Only the submitting student and the course's instructor may do this.
    /// </summary>
    Task<Submission> GetDetailAsync(int userId, int submissionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the text of one file of a submission. Same access rules as GetDetailAsync.
    /// </summary>
    Task<string> ReadFileAsync(int userId, int submissionId, int fileId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the student's submission, or overwrites the existing one (replacing its files and feedback).
    /// Rejected after the assignment end date or once the submission has been graded.
    /// </summary>
    Task<Submission> SubmitAsync(int studentId, int assignmentId, IReadOnlyList<SubmissionUpload> files, string? notes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a submission and its stored files.
    /// </summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
