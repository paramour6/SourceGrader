using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public interface IAssignmentService
{
    Task<Assignment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Assignment>> GetForCourseAsync(int courseId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Assignment>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets assignments past their end date that are ready for instructor review.
    /// </summary>
    Task<IReadOnlyList<Assignment>> GetReadyForReviewAsync(int? courseId = null, CancellationToken cancellationToken = default);

    Task<Assignment> CreateAsync(Assignment assignment, CancellationToken cancellationToken = default);
    Task UpdateAsync(Assignment assignment, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
