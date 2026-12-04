using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

/// <summary>
/// Data access for submissions.
/// </summary>
public interface ISubmissionRepository : IRepository<Submission>
{
    /// <summary>
    /// Gets the student's submission for an assignment.
    /// </summary>
    Task<Submission?> GetByStudentAndAssignmentAsync(int studentId, int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all submissions for an assignment.
    /// </summary>
    Task<IReadOnlyList<Submission>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all submissions made by a student.
    /// </summary>
    Task<IReadOnlyList<Submission>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether any submission exists for the assignment.
    /// </summary>
    Task<bool> AnyForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the student has made any submission.
    /// </summary>
    Task<bool> AnyForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a submission (read-only) with its student, assignment and course, files, grade with graded criteria, and feedback loaded.
    /// </summary>
    Task<Submission?> GetWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracks uploaded files for removal.
    /// </summary>
    void RemoveFiles(IEnumerable<SubmissionFile> files);
}
