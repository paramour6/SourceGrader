namespace SourceGrader.Core.Entities;

/// <summary>
/// An assignment in a course that students submit source code for.
/// </summary>
public class Assignment
{
    /// <summary>
    /// The ID of the assignment.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The name of the assignment.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The description of the assignment.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The start date of the assignment, when submissions can be made.
    /// </summary>
    public DateTime StartDate { get; set; }

    /// <summary>
    /// The end date of the assignment, when sumbissions can no longer be made.
    /// </summary>
    public DateTime EndDate { get; set; }

    /// <summary>
    /// The ID of the course the assignment belongs to.
    /// </summary>
    public int CourseId { get; set; }
    /// <summary>
    /// The course the assignment belongs to.
    /// </summary>
    public Course Course { get; set; } = null!;

    /// <summary>
    /// The optional ID of the rubric the assignment references.
    /// </summary>
    public int? RubricId { get; set; }
    /// <summary>
    /// The optional rubric the assignment references.
    /// </summary>
    public Rubric? Rubric { get; set; }

    /// <summary>
    /// The collection of submissions made for this assignment.
    /// </summary>
    public ICollection<Submission> Submissions { get; set; } = [];
}
