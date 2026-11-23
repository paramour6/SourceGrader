using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Business operations for rubrics and their criteria.
/// </summary>
public interface IRubricService
{
    /// <summary>
    /// Gets a rubric by id, or null if it does not exist.
    /// </summary>
    Task<Rubric?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the rubric attached to an assignment, or null if there is none.
    /// </summary>
    Task<Rubric?> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a rubric (with its criteria) and attaches it to the assignment.
    /// </summary>
    Task<Rubric> CreateForAssignmentAsync(int assignmentId, Rubric rubric, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a rubric.
    /// </summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a criteria to an existing rubric.
    /// </summary>
    Task<RubricCriteria> AddCriteriaAsync(int rubricId, RubricCriteria criteria, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a rubric criteria.
    /// </summary>
    Task UpdateCriteriaAsync(RubricCriteria criteria, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a criteria from its rubric.
    /// </summary>
    Task RemoveCriteriaAsync(int criteriaId, CancellationToken cancellationToken = default);
}
