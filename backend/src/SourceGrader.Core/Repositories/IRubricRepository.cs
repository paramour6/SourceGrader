using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

/// <summary>
/// Data access for rubrics and their criteria.
/// </summary>
public interface IRubricRepository : IRepository<Rubric>
{
    /// <summary>
    /// Gets a rubric with its criteria loaded.
    /// </summary>
    Task<Rubric?> GetWithCriteriaAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single rubric criteria by its ID.
    /// </summary>
    Task<RubricCriteria?> GetCriteriaByIdAsync(int criteriaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracks a new rubric criteria for insertion.
    /// </summary>
    void AddCriteria(RubricCriteria criteria);

    /// <summary>
    /// Tracks a rubric criteria as modified.
    /// </summary>
    void UpdateCriteria(RubricCriteria criteria);

    /// <summary>
    /// Tracks a rubric criteria for removal.
    /// </summary>
    void RemoveCriteria(RubricCriteria criteria);
}
