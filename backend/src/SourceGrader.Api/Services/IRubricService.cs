using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public interface IRubricService
{
    Task<Rubric?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Rubric?> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a rubric (with its criteria) and attaches it to the assignment.
    /// </summary>
    Task<Rubric> CreateForAssignmentAsync(int assignmentId, Rubric rubric, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<RubricCriteria> AddCriteriaAsync(int rubricId, RubricCriteria criteria, CancellationToken cancellationToken = default);
    Task UpdateCriteriaAsync(RubricCriteria criteria, CancellationToken cancellationToken = default);
    Task RemoveCriteriaAsync(int criteriaId, CancellationToken cancellationToken = default);
}
