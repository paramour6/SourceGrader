namespace SourceGrader.Core.Entities;

/// <summary>
/// A grading rubric made up of criteria.
/// </summary>
public class Rubric
{
    /// <summary>
    /// The ID of the rubric.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The total points the rubric (and its assignment) is worth.
    /// </summary>
    public int PointsTotal { get; set; }

    /// <summary>
    /// The assignment that uses this rubric.
    /// </summary>
    public Assignment? Assignment { get; set; }

    /// <summary>
    /// The collection of criteria that make up the rubric.
    /// </summary>
    public ICollection<RubricCriteria> Criteria { get; set; } = [];
}
