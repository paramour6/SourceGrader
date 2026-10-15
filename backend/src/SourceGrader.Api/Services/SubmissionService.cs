using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public class SubmissionService : ISubmissionService
{
    public Task<Submission?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<Submission?> GetForStudentAsync(int studentId, int assignmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<Submission>> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<Submission>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<Submission> SubmitAsync(int studentId, int assignmentId, string uploadedFilesUrl, string? notes, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
