using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the rubric repository.
/// </summary>
public class RubricRepository(SourceGraderDbContext context) : Repository<Rubric>(context), IRubricRepository
{
    /// <summary>
    /// Gets a rubric with its criteria loaded.
    /// </summary>
    public async Task<Rubric?> GetWithCriteriaAsync(int id, CancellationToken cancellationToken = default)
        => await Set.Include(r => r.Criteria).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    /// <summary>
    /// Gets a single rubric criteria by its ID.
    /// </summary>
    public async Task<RubricCriteria?> GetCriteriaByIdAsync(int criteriaId, CancellationToken cancellationToken = default)
        => await Context.RubricCriterias.FirstOrDefaultAsync(c => c.Id == criteriaId, cancellationToken);

    /// <summary>
    /// Tracks a new rubric criteria for insertion.
    /// </summary>
    public void AddCriteria(RubricCriteria criteria) => Context.RubricCriterias.Add(criteria);

    /// <summary>
    /// Tracks a rubric criteria as modified.
    /// </summary>
    public void UpdateCriteria(RubricCriteria criteria) => Context.RubricCriterias.Update(criteria);

    /// <summary>
    /// Tracks a rubric criteria for removal.
    /// </summary>
    public void RemoveCriteria(RubricCriteria criteria) => Context.RubricCriterias.Remove(criteria);
}
