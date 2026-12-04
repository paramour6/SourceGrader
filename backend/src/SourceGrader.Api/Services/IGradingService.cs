namespace SourceGrader.Api.Services;

/// <summary>
/// The points an instructor awards for one rubric criteria.
/// </summary>
/// <param name="RubricCriteriaId">The rubric criteria being scored.</param>
/// <param name="PointsReceived">The points awarded, from 0 to the criteria's worth.</param>
/// <param name="Message">An optional comment on the score.</param>
public record CriteriaScore(int RubricCriteriaId, int PointsReceived, string? Message);

/// <summary>
/// Business operations for grading submissions.
/// </summary>
public interface IGradingService
{
    /// <summary>
    /// Grades a submission against its assignment's rubric (replacing an earlier grade). Every rubric criteria
    /// must be scored exactly once. Only the course's instructor may do this.
    /// </summary>
    Task GradeSubmissionAsync(int instructorId, int submissionId, IReadOnlyList<CriteriaScore> scores, CancellationToken cancellationToken = default);
}
