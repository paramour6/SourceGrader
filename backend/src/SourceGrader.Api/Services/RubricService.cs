using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Placeholder implementation of rubric operations; not implemented yet.
/// </summary>
public class RubricService : IRubricService
{
    /// <summary>Not implemented yet.</summary>
    public Task<Rubric?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<Rubric?> GetForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<Rubric> CreateForAssignmentAsync(int assignmentId, Rubric rubric, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<RubricCriteria> AddCriteriaAsync(int rubricId, RubricCriteria criteria, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task UpdateCriteriaAsync(RubricCriteria criteria, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task RemoveCriteriaAsync(int criteriaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
