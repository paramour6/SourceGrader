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
    /// Gets assignments whose end date has passed (ready for review), optionally for one course and/or one instructor's courses.
    /// </summary>
    Task<IReadOnlyList<Assignment>> GetEndedAsync(int? courseId = null, int? instructorId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the rubric is already attached to an assignment other than <paramref name="excludeAssignmentId"/>.
    /// </summary>
    Task<bool> IsRubricInUseAsync(int rubricId, int? excludeAssignmentId = null, CancellationToken cancellationToken = default);
}
