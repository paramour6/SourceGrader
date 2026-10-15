using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

public class RubricRepository(SourceGraderDbContext context) : Repository<Rubric>(context), IRubricRepository
{
    public async Task<Rubric?> GetWithCriteriaAsync(int id, CancellationToken cancellationToken = default)
        => await Set.Include(r => r.Criteria).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<RubricCriteria?> GetCriteriaByIdAsync(int criteriaId, CancellationToken cancellationToken = default)
        => await Context.RubricCriterias.FirstOrDefaultAsync(c => c.Id == criteriaId, cancellationToken);

    public void AddCriteria(RubricCriteria criteria) => Context.RubricCriterias.Add(criteria);

    public void UpdateCriteria(RubricCriteria criteria) => Context.RubricCriterias.Update(criteria);

    public void RemoveCriteria(RubricCriteria criteria) => Context.RubricCriterias.Remove(criteria);
}
