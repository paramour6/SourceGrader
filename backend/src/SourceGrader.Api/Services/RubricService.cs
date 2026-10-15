using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public class RubricService : IRubricService
{
    public Task<Rubric?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<Rubric?> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<Rubric> CreateForAssignmentAsync(int assignmentId, Rubric rubric, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<RubricCriteria> AddCriteriaAsync(int rubricId, RubricCriteria criteria, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task UpdateCriteriaAsync(RubricCriteria criteria, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task RemoveCriteriaAsync(int criteriaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
