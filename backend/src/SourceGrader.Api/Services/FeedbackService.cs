using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public class FeedbackService : IFeedbackService
{
    public Task<IReadOnlyList<Feedback>> GetForSubmissionAsync(int submissionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<Feedback>> GetForFileAsync(int submissionId, string fileUrl, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<Feedback> AddAsync(int submissionId, Feedback feedback, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task UpdateAsync(Feedback feedback, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
