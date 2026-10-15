using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public interface IFeedbackService
{
    Task<IReadOnlyList<Feedback>> GetForSubmissionAsync(int submissionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Feedback>> GetForFileAsync(int submissionId, string fileUrl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds feedback to a submission; line numbers are null for file-level or general feedback.
    /// </summary>
    Task<Feedback> AddAsync(int submissionId, Feedback feedback, CancellationToken cancellationToken = default);
    Task UpdateAsync(Feedback feedback, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
