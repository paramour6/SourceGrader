using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Auth;
using SourceGrader.Api.Dtos;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Controllers;

/// <summary>
/// Controller for managing assignments.
/// </summary>
[ApiController]
[Authorize]
public class AssignmentController(
    IAssignmentService assignmentService,
    ICourseService courseService,
    ILogger<AssignmentController> logger) : ControllerBase
{
    /// <summary>
    /// Lists the assignments of a course in the order they were added.
    /// </summary>
    [HttpGet("api/courses/{courseId:int}/assignments")]
    public async Task<ActionResult<IReadOnlyList<AssignmentDto>>> GetForCourse(int courseId, CancellationToken cancellationToken)
    {
        await courseService.GetForUserAsync(User.GetUserId(), courseId, cancellationToken);

        var assignments = await assignmentService.GetForCourseAsync(courseId, cancellationToken);
        return assignments.OrderBy(a => a.Id).Select(a => a.ToDto()).ToList();
    }

    /// <summary>
    /// Gets a single assignment visible to the caller.
    /// </summary>
    [HttpGet("api/assignments/{id:int}")]
    public async Task<ActionResult<AssignmentDto>> Get(int id, CancellationToken cancellationToken)
    {
        var assignment = await assignmentService.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Assignment {id} was not found.");
        await courseService.GetForUserAsync(User.GetUserId(), assignment.CourseId, cancellationToken);

        return assignment.ToDto();
    }

    /// <summary>
    /// Creates an assignment in a course owned by the calling instructor.
    /// </summary>
    [HttpPost("api/courses/{courseId:int}/assignments")]
    [Authorize(Policy = Policies.InstructorOnly)]
    [ProducesResponseType<AssignmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AssignmentDto>> Create(int courseId, CreateAssignmentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var created = await assignmentService.CreateAsync(userId, new Assignment
        {
            CourseId = courseId,
            Name = request.Name,
            Description = request.Description ?? string.Empty,
            StartDate = request.StartDate!.Value,
            EndDate = request.EndDate!.Value,
        }, cancellationToken);

        logger.LogInformation("Instructor {UserId} created assignment {AssignmentId} in course {CourseId}", userId, created.Id, courseId);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created.ToDto());
    }

    /// <summary>
    /// Deletes an assignment owned by the calling instructor.
    /// </summary>
    [HttpDelete("api/assignments/{id:int}")]
    [Authorize(Policy = Policies.InstructorOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await assignmentService.DeleteAsync(userId, id, cancellationToken);

        logger.LogInformation("Instructor {UserId} deleted assignment {AssignmentId}", userId, id);
        return NoContent();
    }
}
