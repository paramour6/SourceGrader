using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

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
    /// Gets all submissions for an assignment.
    /// </summary>
    Task<IReadOnlyList<Submission>> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all submissions made by a student.
    /// </summary>
    Task<IReadOnlyList<Submission>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the student's submission, or overwrites the existing one. Rejected after the assignment end date.
    /// </summary>
    Task<Submission> SubmitAsync(int studentId, int assignmentId, string uploadedFilesUrl, string? notes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a submission.
    /// </summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
