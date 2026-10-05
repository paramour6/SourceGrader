namespace SourceGrader.Core.Entities;

/// <summary>
/// Links a graded criteria to its graded assignment. Criteria are inserted before the graded assignment exists,
/// so the backend creates this link afterwards.
/// </summary>
public class GradedAssignmentCriteria
{
    /// <summary>
    /// The ID of the link.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The ID of the graded criteria.
    /// </summary>
    public int GradedCriteriaId { get; set; }
    /// <summary>
    /// The graded criteria.
    /// </summary>
    public GradedCriteria GradedCriteria { get; set; } = null!;

    /// <summary>
    /// The ID of the graded assignment the criteria belongs to.
    /// </summary>
    public int GradedAssignmentId { get; set; }
    /// <summary>
    /// The graded assignment the criteria belongs to.
    /// </summary>
    public GradedAssignment GradedAssignment { get; set; } = null!;
}
