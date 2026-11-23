namespace SourceGrader.Core.Entities;

/// <summary>
/// The grade given to a submission.
/// </summary>
public class GradedAssignment
{
    /// <summary>
    /// The ID of the graded assignment.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The UTC date the submission was graded.
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// The total points the student received.
    /// </summary>
    public int TotalPointsReceived { get; set; }

    /// <summary>
    /// The ID of the graded submission (one-to-one).
    /// </summary>
    public int SubmissionId { get; set; }
    /// <summary>
    /// The graded submission.
    /// </summary>
    public Submission Submission { get; set; } = null!;

    /// <summary>
    /// The collection of links to the graded criteria that make up this grade.
    /// </summary>
    public ICollection<GradedAssignmentCriteria> GradedAssignmentCriterias { get; set; } = [];
}
