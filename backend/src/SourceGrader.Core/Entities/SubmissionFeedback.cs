namespace SourceGrader.Core.Entities;

/// <summary>
/// Links a feedback record to the submission it was left on.
/// </summary>
public class SubmissionFeedback
{
    /// <summary>
    /// The ID of the link.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The ID of the feedback.
    /// </summary>
    public int FeedbackId { get; set; }
    /// <summary>
    /// The feedback.
    /// </summary>
    public Feedback Feedback { get; set; } = null!;

    /// <summary>
    /// The ID of the submission the feedback was left on.
    /// </summary>
    public int SubmissionId { get; set; }
    /// <summary>
    /// The submission the feedback was left on.
    /// </summary>
    public Submission Submission { get; set; } = null!;
}
