using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public interface IGradingService
{
    Task<GradedAssignment?> GetForSubmissionAsync(int submissionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GradedAssignment>> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GradedAssignment>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grades a submission in one transaction: inserts the graded criteria, then the graded assignment, then links them.
    /// </summary>
    Task<GradedAssignment> GradeSubmissionAsync(int submissionId, IReadOnlyList<GradedCriteria> gradedCriteria, CancellationToken cancellationToken = default);
    Task<GradedAssignment> UpdateGradeAsync(int submissionId, IReadOnlyList<GradedCriteria> gradedCriteria, CancellationToken cancellationToken = default);
    Task DeleteGradeAsync(int submissionId, CancellationToken cancellationToken = default);
}
