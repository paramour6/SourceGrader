using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Creates and retrieves the rubric of an assignment.
/// </summary>
public class RubricService(IUnitOfWork unitOfWork, ILogger<RubricService> logger) : IRubricService
{
    private const int MaxCriteria = 50;
    private const int MaxPointsPerCriteria = 1000;

    /// <summary>
    /// Gets the rubric (with its criteria) attached to an assignment, or null if there is none.
    /// Only the course's instructor and enrolled students may do this.
    /// </summary>
    public async Task<Rubric?> GetForAssignmentAsync(int userId, int assignmentId, CancellationToken cancellationToken = default)
    {
        var assignment = await unitOfWork.Assignments.GetWithRubricAsync(assignmentId, cancellationToken)
            ?? throw new NotFoundException($"Assignment {assignmentId} was not found.");

        if (assignment.Course.InstructorId != userId
            && !await unitOfWork.Courses.IsEnrolledAsync(assignment.CourseId, userId, cancellationToken))
        {
            throw new ForbiddenException("You do not have access to this assignment.");
        }

        return assignment.Rubric;
    }

    /// <summary>
    /// Creates a rubric from the criteria and attaches it to the assignment. Only the course's instructor may do this,
    /// and only when the assignment has no rubric yet.
    /// </summary>
    public async Task<Rubric> CreateForAssignmentAsync(int instructorId, int assignmentId, IReadOnlyList<RubricCriteria> criteria, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var assignment = await unitOfWork.Assignments.GetWithRubricAsync(assignmentId, cancellationToken)
            ?? throw new NotFoundException($"Assignment {assignmentId} was not found.");

        if (assignment.Course.InstructorId != instructorId)
        {
            throw new ForbiddenException("You can only manage assignments in your own courses.");
        }

        if (assignment.Rubric is not null)
        {
            throw new ConflictException("This assignment already has a rubric.");
        }

        if (criteria.Count == 0)
        {
            throw new InvalidRequestException("A rubric needs at least one criteria.");
        }

        if (criteria.Count > MaxCriteria)
        {
            throw new InvalidRequestException($"A rubric can have at most {MaxCriteria} criteria.");
        }

        var rubric = new Rubric();
        foreach (var item in criteria)
        {
            var name = item.Name?.Trim() ?? string.Empty;
            if (name.Length == 0 || name.Length > 200)
            {
                throw new InvalidRequestException("Each criteria needs a name of up to 200 characters.");
            }

            if (item.PointsWorth < 1 || item.PointsWorth > MaxPointsPerCriteria)
            {
                throw new InvalidRequestException($"\"{name}\" must be worth between 1 and {MaxPointsPerCriteria} points.");
            }

            rubric.Criteria.Add(new RubricCriteria
            {
                Name = name,
                Description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description.Trim(),
                PointsWorth = item.PointsWorth,
            });
        }

        rubric.PointsTotal = rubric.Criteria.Sum(c => c.PointsWorth);
        unitOfWork.Rubrics.Add(rubric);
        assignment.Rubric = rubric;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            // A concurrent request attached a rubric first.
            logger.LogWarning(ex, "Concurrent rubric creation for assignment {AssignmentId}", assignmentId);
            throw new ConflictException("This assignment already has a rubric.");
        }

        return rubric;
    }
}
