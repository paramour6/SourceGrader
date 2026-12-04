using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the feedback repository.
/// </summary>
public class FeedbackRepository(SourceGraderDbContext context) : Repository<Feedback>(context), IFeedbackRepository
{
    /// <summary>
    /// Gets all feedback left on a submission.
    /// </summary>
    public async Task<IReadOnlyList<Feedback>> GetBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Where(f => f.SubmissionFeedback!.SubmissionId == submissionId)
            .OrderBy(f => f.FileUrl).ThenBy(f => f.LineStart)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Gets the feedback left on one file of a submission.
    /// </summary>
    public async Task<IReadOnlyList<Feedback>> GetBySubmissionAndFileAsync(int submissionId, string fileUrl, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Where(f => f.SubmissionFeedback!.SubmissionId == submissionId && f.FileUrl == fileUrl)
            .OrderBy(f => f.LineStart)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Gets a feedback entry (tracked) with its submission, assignment, and course loaded.
    /// </summary>
    public async Task<Feedback?> GetWithSubmissionAsync(int id, CancellationToken cancellationToken = default)
        => await Set
            .Include(f => f.SubmissionFeedback!)
                .ThenInclude(sf => sf.Submission)
                    .ThenInclude(s => s.Assignment)
                        .ThenInclude(a => a.Course)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

    /// <summary>
    /// Tracks all feedback left on a submission for removal (the SubmissionFeedback links cascade).
    /// </summary>
    public async Task RemoveBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default)
        => Set.RemoveRange(await Set
            .Where(f => f.SubmissionFeedback!.SubmissionId == submissionId)
            .ToListAsync(cancellationToken));

    /// <summary>
    /// Tracks the feedback together with its link to the submission.
    /// </summary>
    public void AddForSubmission(Feedback feedback, int submissionId)
    {
        feedback.SubmissionFeedback = new SubmissionFeedback { SubmissionId = submissionId };
        Set.Add(feedback);
    }
}
