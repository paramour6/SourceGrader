using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Placeholder implementation of feedback operations; not implemented yet.
/// </summary>
public class FeedbackService : IFeedbackService
{
    /// <summary>Not implemented yet.</summary>
    public Task<IReadOnlyList<Feedback>> GetForSubmissionAsync(int submissionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<IReadOnlyList<Feedback>> GetForFileAsync(int submissionId, string fileUrl, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task<Feedback> AddAsync(int submissionId, Feedback feedback, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task UpdateAsync(Feedback feedback, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    /// <summary>Not implemented yet.</summary>
    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
