namespace SourceGrader.Core.Entities;

/// <summary>
/// A file-level, line-specific, or general comment left on a submission.
/// </summary>
public class Feedback
{
    /// <summary>
    /// The ID of the feedback.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The blob storage location of the file being commented on.
    /// </summary>
    public string FileUrl { get; set; } = string.Empty;

    /// <summary>
    /// The first line the feedback applies to, or null for file-level or general feedback.
    /// </summary>
    public int? LineStart { get; set; }

    /// <summary>
    /// The last line the feedback applies to, or null for file-level or general feedback.
    /// </summary>
    public int? LineEnd { get; set; }

    /// <summary>
    /// The first character (1-based) on LineStart the feedback applies to, or null when it applies to whole lines.
    /// Only set together with a single-line range.
    /// </summary>
    public int? ColumnStart { get; set; }

    /// <summary>
    /// The last character (1-based, inclusive) on LineStart the feedback applies to, or null when it applies to whole lines.
    /// </summary>
    public int? ColumnEnd { get; set; }

    /// <summary>
    /// The feedback message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Whether the feedback was written by the student (otherwise by the instructor).
    /// </summary>
    public bool FromStudent { get; set; }

    /// <summary>
    /// The link to the submission this feedback belongs to.
    /// </summary>
    public SubmissionFeedback? SubmissionFeedback { get; set; }
}
