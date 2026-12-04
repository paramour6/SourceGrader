using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Auth;
using SourceGrader.Api.Dtos;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Api.Services.Uploads;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Controllers;

/// <summary>
/// Controller for submissions: students upload their work, instructors browse it.
/// </summary>
[ApiController]
[Authorize]
public class SubmissionController(
    ISubmissionService submissionService,
    ICourseService courseService,
    ILogger<SubmissionController> logger) : ControllerBase
{
    /// <summary>
    /// Lists the caller's submissions in a course.
    /// </summary>
    [HttpGet("api/courses/{courseId:int}/submissions/mine")]
    [Authorize(Policy = Policies.StudentOnly)]
    public async Task<ActionResult<IReadOnlyList<SubmissionDto>>> GetMineForCourse(int courseId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await courseService.GetForUserAsync(userId, courseId, cancellationToken);

        var submissions = await submissionService.GetForStudentAsync(userId, cancellationToken);
        return submissions.Where(s => s.Assignment.CourseId == courseId).Select(s => s.ToDto()).ToList();
    }

    /// <summary>
    /// Submits (or resubmits) the caller's source code files for an assignment.
    /// </summary>
    [HttpPost("api/assignments/{assignmentId:int}/submission")]
    [Authorize(Policy = Policies.StudentOnly)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<ActionResult<SubmissionDto>> Submit(int assignmentId, [FromForm] SubmitAssignmentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var uploads = ReadUploads(request);
        var submission = await submissionService.SubmitAsync(userId, assignmentId, uploads, request.Notes, cancellationToken);

        logger.LogInformation("Student {UserId} submitted {FileCount} file(s) to assignment {AssignmentId}", userId, submission.Files.Count, assignmentId);
        return submission.ToDto();
    }

    /// <summary>
    /// Lists every student in the assignment's course with the state of their submission (instructor only).
    /// </summary>
    [HttpGet("api/assignments/{assignmentId:int}/submissions")]
    [Authorize(Policy = Policies.InstructorOnly)]
    public async Task<ActionResult<IReadOnlyList<SubmissionRosterEntryDto>>> GetRoster(int assignmentId, CancellationToken cancellationToken)
    {
        var roster = await submissionService.GetRosterAsync(User.GetUserId(), assignmentId, cancellationToken);
        return roster.Select(e => e.ToDto()).ToList();
    }

    /// <summary>
    /// Gets a submission with its files, grade, and feedback (the submitting student or the course's instructor).
    /// </summary>
    [HttpGet("api/submissions/{id:int}")]
    public async Task<ActionResult<SubmissionDetailDto>> Get(int id, CancellationToken cancellationToken)
    {
        var submission = await submissionService.GetDetailAsync(User.GetUserId(), id, cancellationToken);
        return submission.ToDetailDto(User.IsInRole(nameof(UserRole.Instructor)));
    }

    /// <summary>
    /// Gets the text of one file of a submission (the submitting student or the course's instructor).
    /// </summary>
    [HttpGet("api/submissions/{id:int}/files/{fileId:int}")]
    public async Task<ContentResult> GetFile(int id, int fileId, CancellationToken cancellationToken)
    {
        var text = await submissionService.ReadFileAsync(User.GetUserId(), id, fileId, cancellationToken);
        return Content(text, "text/plain; charset=utf-8");
    }

    // Leaves room for form overhead on top of the largest allowed submission.
    private const int MaxRequestBytes = 30_000_000;

    private static List<SubmissionUpload> ReadUploads(SubmitAssignmentRequest request)
    {
        var uploads = new List<SubmissionUpload>();
        long budget = SubmissionUploads.MaxTotalBytes;

        for (var i = 0; i < request.Files.Count; i++)
        {
            var file = request.Files[i];
            var path = i < request.Paths.Count && !string.IsNullOrWhiteSpace(request.Paths[i]) ? request.Paths[i] : file.FileName;

            if (file.Length > budget)
            {
                throw new InvalidRequestException($"The files exceed the {SubmissionUploads.MaxTotalBytes / 1024 / 1024} MB limit.");
            }

            using var stream = file.OpenReadStream();
            if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                var extracted = SubmissionUploads.ExtractZip(stream, budget);
                budget -= extracted.Sum(f => (long)f.Content.Length);
                uploads.AddRange(extracted);
                continue;
            }

            using var buffer = new MemoryStream((int)file.Length);
            stream.CopyTo(buffer);
            budget -= buffer.Length;
            uploads.Add(new SubmissionUpload(path, buffer.ToArray()));
        }

        return uploads;
    }
}
