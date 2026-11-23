using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Business operations for submission feedback.
/// </summary>
public interface IFeedbackService
{
    /// <summary>
    /// Gets all feedback on a submission.
    /// </summary>
    Task<IReadOnlyList<Feedback>> GetForSubmissionAsync(int submissionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the feedback on one file of a submission.
    /// </summary>
    Task<IReadOnlyList<Feedback>> GetForFileAsync(int submissionId, string fileUrl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds feedback to a submission; line numbers are null for file-level or general feedback.
    /// </summary>
    Task<Feedback> AddAsync(int submissionId, Feedback feedback, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing feedback entry.
    /// </summary>
    Task UpdateAsync(Feedback feedback, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a feedback entry.
    /// </summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
