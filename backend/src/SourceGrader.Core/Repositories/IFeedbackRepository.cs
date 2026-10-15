using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

public interface IFeedbackRepository : IRepository<Feedback>
{
    Task<IReadOnlyList<Feedback>> GetBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Feedback>> GetBySubmissionAndFileAsync(int submissionId, string fileUrl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracks the feedback together with its <see cref="SubmissionFeedback"/> link to the submission.
    /// </summary>
    void AddForSubmission(Feedback feedback, int submissionId);
}
