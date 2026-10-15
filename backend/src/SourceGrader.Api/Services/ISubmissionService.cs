using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public interface ISubmissionService
{
    Task<Submission?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Submission?> GetForStudentAsync(int studentId, int assignmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Submission>> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Submission>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the student's submission, or overwrites the existing one. Rejected after the assignment end date.
    /// </summary>
    Task<Submission> SubmitAsync(int studentId, int assignmentId, string uploadedFilesUrl, string? notes, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
