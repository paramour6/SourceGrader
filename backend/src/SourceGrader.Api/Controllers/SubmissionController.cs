using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Auth;
using SourceGrader.Api.Dtos;
using SourceGrader.Api.Services;

namespace SourceGrader.Api.Controllers;

/// <summary>
/// Controller for a student's submissions.
/// </summary>
[ApiController]
[Authorize(Policy = Policies.StudentOnly)]
public class SubmissionController(
    ISubmissionService submissionService,
    ICourseService courseService,
    ILogger<SubmissionController> logger) : ControllerBase
{
    /// <summary>
    /// Lists the caller's submissions in a course.
    /// </summary>
    [HttpGet("api/courses/{courseId:int}/submissions/mine")]
    public async Task<ActionResult<IReadOnlyList<SubmissionDto>>> GetMineForCourse(int courseId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await courseService.GetForUserAsync(userId, courseId, cancellationToken);

        var submissions = await submissionService.GetForStudentAsync(userId, cancellationToken);
        return submissions.Where(s => s.Assignment.CourseId == courseId).Select(s => s.ToDto()).ToList();
    }

    /// <summary>
    /// Submits (or resubmits) the caller's work for an assignment. File upload is not implemented yet,
    /// so this only records the submission.
    /// </summary>
    [HttpPost("api/assignments/{assignmentId:int}/submission")]
    public async Task<ActionResult<SubmissionDto>> Submit(int assignmentId, SubmitAssignmentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var submission = await submissionService.SubmitAsync(userId, assignmentId, string.Empty, request.Notes, cancellationToken);

        logger.LogInformation("Student {UserId} submitted assignment {AssignmentId}", userId, assignmentId);
        return submission.ToDto();
    }
}
