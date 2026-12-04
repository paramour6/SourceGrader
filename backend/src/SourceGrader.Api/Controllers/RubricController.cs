using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Auth;
using SourceGrader.Api.Dtos;
using SourceGrader.Api.Services;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Controllers;

/// <summary>
/// Controller for the rubric of an assignment.
/// </summary>
[ApiController]
[Authorize]
[Route("api/assignments/{assignmentId:int}/rubric")]
public class RubricController(IRubricService rubricService, ILogger<RubricController> logger) : ControllerBase
{
    /// <summary>
    /// Gets the assignment's rubric, or 204 No Content when it has none.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<RubricDto>> Get(int assignmentId, CancellationToken cancellationToken)
    {
        var rubric = await rubricService.GetForAssignmentAsync(User.GetUserId(), assignmentId, cancellationToken);
        return rubric is null ? NoContent() : rubric.ToDto();
    }

    /// <summary>
    /// Adds a rubric to an assignment that has none (instructor only).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Policies.InstructorOnly)]
    public async Task<ActionResult<RubricDto>> Create(int assignmentId, CreateRubricRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var rubric = await rubricService.CreateForAssignmentAsync(
            userId,
            assignmentId,
            request.Criteria.Select(c => new RubricCriteria { Name = c.Name, Description = c.Description, PointsWorth = c.PointsWorth }).ToList(),
            cancellationToken);

        logger.LogInformation("Instructor {UserId} added rubric {RubricId} to assignment {AssignmentId}", userId, rubric.Id, assignmentId);
        return CreatedAtAction(nameof(Get), new { assignmentId }, rubric.ToDto());
    }
}
