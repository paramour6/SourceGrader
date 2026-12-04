namespace SourceGrader.Core.Entities;

/// <summary>
/// A student's source code submission for an assignment (one per student per assignment).
/// </summary>
public class Submission
{
    /// <summary>
    /// The ID of the submission.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The UTC date the submission was made (or last overwritten).
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// The location of the uploaded source code files in blob storage.
    /// </summary>
    public string UploadedFilesUrl { get; set; } = string.Empty;

    /// <summary>
    /// The optional notes the student left for the instructor, such as roadblocks or setbacks.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// The ID of the student who made the submission.
    /// </summary>
    public int StudentId { get; set; }
    /// <summary>
    /// The student who made the submission.
    /// </summary>
    public User Student { get; set; } = null!;

    /// <summary>
    /// The ID of the assignment the submission is for.
    /// </summary>
    public int AssignmentId { get; set; }
    /// <summary>
    /// The assignment the submission is for.
    /// </summary>
    public Assignment Assignment { get; set; } = null!;

    /// <summary>
    /// The optional grade given to this submission.
    /// </summary>
    public GradedAssignment? GradedAssignment { get; set; }

    /// <summary>
    /// The uploaded source code files.
    /// </summary>
    public ICollection<SubmissionFile> Files { get; set; } = [];

    /// <summary>
    /// The collection of links to feedback left on this submission.
    /// </summary>
    public ICollection<SubmissionFeedback> SubmissionFeedbacks { get; set; } = [];
}
