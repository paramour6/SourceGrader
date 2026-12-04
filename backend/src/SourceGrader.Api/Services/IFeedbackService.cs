using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// The location and message of a comment an instructor leaves on a file of a submission.
/// </summary>
/// <param name="FileUrl">The blob name of the commented file (SubmissionFile.BlobName).</param>
/// <param name="LineStart">The first commented line (1-based), or null for file-level feedback.</param>
/// <param name="LineEnd">The last commented line; defaults to LineStart.</param>
/// <param name="ColumnStart">The first commented character (1-based) of a single line, or null for whole lines.</param>
/// <param name="ColumnEnd">The last commented character (inclusive) of a single line.</param>
/// <param name="Message">The comment.</param>
public record FeedbackInput(string FileUrl, int? LineStart, int? LineEnd, int? ColumnStart, int? ColumnEnd, string Message);

/// <summary>
/// Business operations for instructor feedback on submissions.
/// </summary>
public interface IFeedbackService
{
    /// <summary>
    /// Adds feedback to a file of a submission. Only the course's instructor may do this.
    /// </summary>
    Task<Feedback> AddAsync(int instructorId, int submissionId, FeedbackInput input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a feedback entry. Only the course's instructor may do this.
    /// </summary>
    Task DeleteAsync(int instructorId, int feedbackId, CancellationToken cancellationToken = default);
}
