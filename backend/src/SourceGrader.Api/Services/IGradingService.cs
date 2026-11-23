using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Business operations for grading submissions.
/// </summary>
public interface IGradingService
{
    /// <summary>
    /// Gets the grade of a submission, or null if it has not been graded.
    /// </summary>
    Task<GradedAssignment?> GetForSubmissionAsync(int submissionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the grades of all submissions for an assignment.
    /// </summary>
    Task<IReadOnlyList<GradedAssignment>> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the grades received by a student.
    /// </summary>
    Task<IReadOnlyList<GradedAssignment>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grades a submission in one transaction: inserts the graded criteria, then the graded assignment, then links them.
    /// </summary>
    Task<GradedAssignment> GradeSubmissionAsync(int submissionId, IReadOnlyList<GradedCriteria> gradedCriteria, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the graded criteria of an already graded submission.
    /// </summary>
    Task<GradedAssignment> UpdateGradeAsync(int submissionId, IReadOnlyList<GradedCriteria> gradedCriteria, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the grade of a submission.
    /// </summary>
    Task DeleteGradeAsync(int submissionId, CancellationToken cancellationToken = default);
}
