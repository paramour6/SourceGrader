using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Grades submissions: graded criteria are inserted first, then the graded assignment, then they are linked.
/// </summary>
public class GradingService(IUnitOfWork unitOfWork, TimeProvider timeProvider, ILogger<GradingService> logger) : IGradingService
{
    private const int MaxMessageLength = 1000;

    /// <summary>
    /// Grades a submission against its assignment's rubric (replacing an earlier grade). Every rubric criteria
    /// must be scored exactly once. Only the course's instructor may do this.
    /// </summary>
    public async Task GradeSubmissionAsync(int instructorId, int submissionId, IReadOnlyList<CriteriaScore> scores, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scores);

        var submission = await unitOfWork.Submissions.GetWithDetailsAsync(submissionId, cancellationToken)
            ?? throw new NotFoundException($"Submission {submissionId} was not found.");
        SubmissionAccess.RequireInstructor(submission, instructorId);

        if (submission.Assignment.RubricId is null)
        {
            throw new InvalidRequestException("Add a rubric to the assignment before grading.");
        }

        var rubric = await unitOfWork.Rubrics.GetWithCriteriaAsync(submission.Assignment.RubricId.Value, cancellationToken)
            ?? throw new NotFoundException($"Rubric {submission.Assignment.RubricId} was not found.");

        var graded = BuildGradedCriteria(rubric, scores);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var existing = await unitOfWork.GradedAssignments.GetBySubmissionIdAsync(submissionId, ct);
                if (existing is not null)
                {
                    await unitOfWork.GradedAssignments.RemoveGradeAsync(existing, ct);
                    await unitOfWork.SaveChangesAsync(ct);
                }

                unitOfWork.GradedAssignments.AddGradedCriteria(graded);
                var gradedAssignment = new GradedAssignment
                {
                    SubmissionId = submissionId,
                    Date = now,
                    TotalPointsReceived = graded.Sum(g => g.PointsReceived),
                };
                unitOfWork.GradedAssignments.Add(gradedAssignment);
                await unitOfWork.SaveChangesAsync(ct);

                foreach (var criteria in graded)
                {
                    unitOfWork.GradedAssignments.LinkCriteria(gradedAssignment.Id, criteria.Id);
                }

                await unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            // A concurrent request graded the same submission first.
            logger.LogWarning(ex, "Concurrent grading of submission {SubmissionId}", submissionId);
            throw new ConflictException("This submission was just graded. Please reload and try again.");
        }
    }

    private static List<GradedCriteria> BuildGradedCriteria(Rubric rubric, IReadOnlyList<CriteriaScore> scores)
    {
        var worth = rubric.Criteria.ToDictionary(c => c.Id, c => c);
        var graded = new List<GradedCriteria>();

        foreach (var score in scores)
        {
            if (!worth.TryGetValue(score.RubricCriteriaId, out var criteria))
            {
                throw new InvalidRequestException($"Criteria {score.RubricCriteriaId} is not part of this assignment's rubric.");
            }

            if (graded.Any(g => g.RubricCriteriaId == criteria.Id))
            {
                throw new InvalidRequestException($"\"{criteria.Name}\" was scored more than once.");
            }

            if (score.PointsReceived < 0 || score.PointsReceived > criteria.PointsWorth)
            {
                throw new InvalidRequestException($"\"{criteria.Name}\" must be scored between 0 and {criteria.PointsWorth}.");
            }

            var message = string.IsNullOrWhiteSpace(score.Message) ? null : score.Message.Trim();
            if (message?.Length > MaxMessageLength)
            {
                throw new InvalidRequestException($"The comment on \"{criteria.Name}\" cannot exceed {MaxMessageLength} characters.");
            }

            graded.Add(new GradedCriteria { RubricCriteriaId = criteria.Id, PointsReceived = score.PointsReceived, Message = message });
        }

        var missing = rubric.Criteria.FirstOrDefault(c => graded.All(g => g.RubricCriteriaId != c.Id));
        if (missing is not null)
        {
            throw new InvalidRequestException($"\"{missing.Name}\" still needs a score.");
        }

        return graded;
    }
}
