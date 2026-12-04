using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Adds and removes instructor feedback on the files of a submission.
/// </summary>
public class FeedbackService(IUnitOfWork unitOfWork) : IFeedbackService
{
    private const int MaxMessageLength = 2000;

    /// <summary>
    /// Adds feedback to a file of a submission. Only the course's instructor may do this.
    /// </summary>
    public async Task<Feedback> AddAsync(int instructorId, int submissionId, FeedbackInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var submission = await unitOfWork.Submissions.GetWithDetailsAsync(submissionId, cancellationToken)
            ?? throw new NotFoundException($"Submission {submissionId} was not found.");
        SubmissionAccess.RequireInstructor(submission, instructorId);

        var message = input.Message?.Trim() ?? string.Empty;
        if (message.Length == 0 || message.Length > MaxMessageLength)
        {
            throw new InvalidRequestException($"A comment needs a message of up to {MaxMessageLength} characters.");
        }

        if (!submission.Files.Any(f => f.BlobName == input.FileUrl))
        {
            throw new InvalidRequestException("The file does not belong to this submission.");
        }

        var (lineStart, lineEnd, columnStart, columnEnd) = ValidateRange(input);
        var feedback = new Feedback
        {
            FileUrl = input.FileUrl,
            LineStart = lineStart,
            LineEnd = lineEnd,
            ColumnStart = columnStart,
            ColumnEnd = columnEnd,
            Message = message,
            FromStudent = false,
        };

        unitOfWork.Feedbacks.AddForSubmission(feedback, submissionId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return feedback;
    }

    /// <summary>
    /// Deletes a feedback entry. Only the course's instructor may do this.
    /// </summary>
    public async Task DeleteAsync(int instructorId, int feedbackId, CancellationToken cancellationToken = default)
    {
        var feedback = await unitOfWork.Feedbacks.GetWithSubmissionAsync(feedbackId, cancellationToken)
            ?? throw new NotFoundException($"Feedback {feedbackId} was not found.");

        SubmissionAccess.RequireInstructor(feedback.SubmissionFeedback!.Submission, instructorId);

        unitOfWork.Feedbacks.Remove(feedback);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static (int? LineStart, int? LineEnd, int? ColumnStart, int? ColumnEnd) ValidateRange(FeedbackInput input)
    {
        if (input.LineStart is null)
        {
            if (input.LineEnd is not null || input.ColumnStart is not null || input.ColumnEnd is not null)
            {
                throw new InvalidRequestException("A line is required when a line end or columns are given.");
            }

            return (null, null, null, null);
        }

        var lineStart = input.LineStart.Value;
        var lineEnd = input.LineEnd ?? lineStart;
        if (lineStart < 1 || lineEnd < lineStart)
        {
            throw new InvalidRequestException("The line range is not valid.");
        }

        if (input.ColumnStart is null && input.ColumnEnd is null)
        {
            return (lineStart, lineEnd, null, null);
        }

        if (input.ColumnStart is null || lineEnd != lineStart)
        {
            throw new InvalidRequestException("Character feedback must be on a single line and give where it starts.");
        }

        var columnEnd = input.ColumnEnd ?? input.ColumnStart.Value;
        if (input.ColumnStart < 1 || columnEnd < input.ColumnStart)
        {
            throw new InvalidRequestException("The character range is not valid.");
        }

        return (lineStart, lineEnd, input.ColumnStart, columnEnd);
    }
}
