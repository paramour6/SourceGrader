using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

/// <summary>
/// Data access for feedback left on submissions.
/// </summary>
public interface IFeedbackRepository : IRepository<Feedback>
{
    /// <summary>
    /// Gets all feedback left on a submission.
    /// </summary>
    Task<IReadOnlyList<Feedback>> GetBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the feedback left on one file of a submission.
    /// </summary>
    Task<IReadOnlyList<Feedback>> GetBySubmissionAndFileAsync(int submissionId, string fileUrl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracks the feedback together with its SubmissionFeedback link to the submission.
    /// </summary>
    void AddForSubmission(Feedback feedback, int submissionId);

    /// <summary>
    /// Gets a feedback entry (tracked) with its submission, assignment, and course loaded.
    /// </summary>
    Task<Feedback?> GetWithSubmissionAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracks all feedback left on a submission for removal.
    /// </summary>
    Task RemoveBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default);
}
