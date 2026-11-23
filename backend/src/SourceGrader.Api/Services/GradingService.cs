using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Placeholder implementation of grading operations; not implemented yet.
/// </summary>
public class GradingService : IGradingService
{
    /// <summary>Not implemented yet.</summary>
    public Task<GradedAssignment?> GetForSubmissionAsync(int submissionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<IReadOnlyList<GradedAssignment>> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<IReadOnlyList<GradedAssignment>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<GradedAssignment> GradeSubmissionAsync(int submissionId, IReadOnlyList<GradedCriteria> gradedCriteria, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<GradedAssignment> UpdateGradeAsync(int submissionId, IReadOnlyList<GradedCriteria> gradedCriteria, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task DeleteGradeAsync(int submissionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
