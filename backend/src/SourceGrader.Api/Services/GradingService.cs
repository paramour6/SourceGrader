using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public class GradingService : IGradingService
{
    public Task<GradedAssignment?> GetForSubmissionAsync(int submissionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<GradedAssignment>> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<GradedAssignment>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<GradedAssignment> GradeSubmissionAsync(int submissionId, IReadOnlyList<GradedCriteria> gradedCriteria, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<GradedAssignment> UpdateGradeAsync(int submissionId, IReadOnlyList<GradedCriteria> gradedCriteria, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task DeleteGradeAsync(int submissionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
