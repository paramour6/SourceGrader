using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Business operations for assignment rubrics.
/// </summary>
public interface IRubricService
{
    /// <summary>
    /// Gets the rubric (with its criteria) attached to an assignment, or null if there is none.
    /// Only the course's instructor and enrolled students may do this.
    /// </summary>
    Task<Rubric?> GetForAssignmentAsync(int userId, int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a rubric from the criteria and attaches it to the assignment. Only the course's instructor may do this,
    /// and only when the assignment has no rubric yet.
    /// </summary>
    Task<Rubric> CreateForAssignmentAsync(int instructorId, int assignmentId, IReadOnlyList<RubricCriteria> criteria, CancellationToken cancellationToken = default);
}
