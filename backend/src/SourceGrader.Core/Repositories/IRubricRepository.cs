using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

public interface IRubricRepository : IRepository<Rubric>
{
    Task<Rubric?> GetWithCriteriaAsync(int id, CancellationToken cancellationToken = default);
    Task<RubricCriteria?> GetCriteriaByIdAsync(int criteriaId, CancellationToken cancellationToken = default);
    void AddCriteria(RubricCriteria criteria);
    void UpdateCriteria(RubricCriteria criteria);
    void RemoveCriteria(RubricCriteria criteria);
}
