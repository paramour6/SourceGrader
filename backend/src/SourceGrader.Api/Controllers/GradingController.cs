using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Auth;
using SourceGrader.Api.Dtos;
using SourceGrader.Api.Services;

namespace SourceGrader.Api.Controllers;

/// <summary>
/// Controller for instructors reviewing submissions: leaving feedback and grading.
/// </summary>
[ApiController]
[Authorize(Policy = Policies.InstructorOnly)]
public class GradingController(
    IFeedbackService feedbackService,
    IGradingService gradingService,
    ILogger<GradingController> logger) : ControllerBase
{
    /// <summary>
    /// Leaves feedback on a line, a range of lines, or characters of a file in a submission.
    /// </summary>
    [HttpPost("api/submissions/{submissionId:int}/feedback")]
    public async Task<ActionResult<FeedbackDto>> AddFeedback(int submissionId, CreateFeedbackRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var feedback = await feedbackService.AddAsync(
            userId,
            submissionId,
            new FeedbackInput(request.FileUrl, request.LineStart, request.LineEnd, request.ColumnStart, request.ColumnEnd, request.Message),
            cancellationToken);

        logger.LogInformation("Instructor {UserId} left feedback {FeedbackId} on submission {SubmissionId}", userId, feedback.Id, submissionId);
        return feedback.ToDto();
    }

    /// <summary>
    /// Deletes a feedback entry.
    /// </summary>
    [HttpDelete("api/feedback/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteFeedback(int id, CancellationToken cancellationToken)
    {
        await feedbackService.DeleteAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Grades a submission against the assignment's rubric, which marks it as Graded.
    /// </summary>
    [HttpPut("api/submissions/{submissionId:int}/grade")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Grade(int submissionId, GradeSubmissionRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await gradingService.GradeSubmissionAsync(
            userId,
            submissionId,
            request.Scores.Select(s => new CriteriaScore(s.RubricCriteriaId, s.PointsReceived, s.Message)).ToList(),
            cancellationToken);

        logger.LogInformation("Instructor {UserId} graded submission {SubmissionId}", userId, submissionId);
        return NoContent();
    }
}
