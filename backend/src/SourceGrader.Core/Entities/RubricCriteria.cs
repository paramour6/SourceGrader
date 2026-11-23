namespace SourceGrader.Core.Entities;

/// <summary>
/// A single graded item within a rubric.
/// </summary>
public class RubricCriteria
{
    /// <summary>
    /// The ID of the criteria.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The name of the criteria.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The optional description of the criteria.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// The maximum points this criteria is worth.
    /// </summary>
    public int PointsWorth { get; set; }

    /// <summary>
    /// The ID of the rubric the criteria belongs to.
    /// </summary>
    public int RubricId { get; set; }
    /// <summary>
    /// The rubric the criteria belongs to.
    /// </summary>
    public Rubric Rubric { get; set; } = null!;
}
