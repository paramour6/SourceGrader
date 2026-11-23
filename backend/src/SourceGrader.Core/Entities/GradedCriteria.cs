namespace SourceGrader.Core.Entities;

/// <summary>
/// The points and message given for one rubric criteria while grading.
/// </summary>
public class GradedCriteria
{
    /// <summary>
    /// The ID of the graded criteria.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The points the student received for this criteria.
    /// </summary>
    public int PointsReceived { get; set; }

    /// <summary>
    /// The optional message the instructor left for this criteria.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// The ID of the rubric criteria being graded.
    /// </summary>
    public int RubricCriteriaId { get; set; }
    /// <summary>
    /// The rubric criteria being graded.
    /// </summary>
    public RubricCriteria RubricCriteria { get; set; } = null!;

    /// <summary>
    /// The link to the graded assignment this criteria belongs to, set after grading is finalized.
    /// </summary>
    public GradedAssignmentCriteria? GradedAssignmentCriteria { get; set; }
}
