using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

public interface IAssignmentRepository : IRepository<Assignment>
{
    /// <summary>
    /// Gets an assignment with its course and rubric (including criteria) loaded.
    /// </summary>
    Task<Assignment?> GetWithRubricAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Assignment>> GetByCourseIdAsync(int courseId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Assignment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets assignments whose end date has passed (ready for review).
    /// </summary>
    Task<IReadOnlyList<Assignment>> GetEndedAsync(int? courseId = null, CancellationToken cancellationToken = default);
}
