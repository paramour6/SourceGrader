using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public class AssignmentService : IAssignmentService
{
    public Task<Assignment?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<Assignment>> GetForCourseAsync(int courseId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<Assignment>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<Assignment>> GetReadyForReviewAsync(int? courseId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<Assignment> CreateAsync(Assignment assignment, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task UpdateAsync(Assignment assignment, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
