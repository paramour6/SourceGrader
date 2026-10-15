using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

public interface ISubmissionRepository : IRepository<Submission>
{
    Task<Submission?> GetByStudentAndAssignmentAsync(int studentId, int assignmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Submission>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Submission>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);
    Task<bool> AnyForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default);
    Task<bool> AnyForStudentAsync(int studentId, CancellationToken cancellationToken = default);
}
