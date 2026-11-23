using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Handles assignment creation, retrieval, update, and deletion, enforcing course ownership.
/// </summary>
public class AssignmentService(IUnitOfWork unitOfWork, ILogger<AssignmentService> logger) : IAssignmentService
{
    /// <summary>
    /// Gets an assignment by id, or null if it does not exist.
    /// </summary>
    public async Task<Assignment?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await unitOfWork.Assignments.GetByIdAsync(id, cancellationToken);

    /// <summary>
    /// Gets the assignments of a course; throws NotFoundException if the course does not exist.
    /// </summary>
    public async Task<IReadOnlyList<Assignment>> GetForCourseAsync(int courseId, CancellationToken cancellationToken = default)
    {
        if (!await unitOfWork.Courses.ExistsAsync(courseId, cancellationToken))
        {
            throw new NotFoundException($"Course {courseId} was not found.");
        }

        return await unitOfWork.Assignments.GetByCourseIdAsync(courseId, cancellationToken);
    }

    /// <summary>
    /// Gets the assignments of the courses a student is enrolled in.
    /// </summary>
    public async Task<IReadOnlyList<Assignment>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default)
        => await unitOfWork.Assignments.GetByStudentIdAsync(studentId, cancellationToken);

    /// <summary>
    /// Gets the instructor's assignments past their end date that are ready for review, optionally for one course.
    /// </summary>
    public async Task<IReadOnlyList<Assignment>> GetReadyForReviewAsync(int instructorId, int? courseId = null, CancellationToken cancellationToken = default)
        => await unitOfWork.Assignments.GetEndedAsync(courseId, instructorId, cancellationToken);

    /// <summary>
    /// Creates an assignment in a course owned by the instructor. The end date must be after the start date.
    /// </summary>
    public async Task<Assignment> CreateAsync(int instructorId, Assignment assignment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        await GetOwnedCourseAsync(instructorId, assignment.CourseId, cancellationToken);

        var newAssignment = new Assignment
        {
            Name = assignment.Name?.Trim() ?? string.Empty,
            Description = assignment.Description?.Trim() ?? string.Empty,
            StartDate = ToUtc(assignment.StartDate),
            EndDate = ToUtc(assignment.EndDate),
            CourseId = assignment.CourseId,
            RubricId = assignment.RubricId,
        };

        Validate(newAssignment);
        await ValidateRubricAsync(newAssignment.RubricId, excludeAssignmentId: null, cancellationToken);

        unitOfWork.Assignments.Add(newAssignment);
        await SaveAsync(newAssignment, cancellationToken);
        return newAssignment;
    }

    /// <summary>
    /// Updates name, description, dates and rubric. The course cannot be changed.
    /// </summary>
    public async Task<Assignment> UpdateAsync(int instructorId, Assignment assignment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        var existing = await unitOfWork.Assignments.GetByIdAsync(assignment.Id, cancellationToken)
            ?? throw new NotFoundException($"Assignment {assignment.Id} was not found.");
        await GetOwnedCourseAsync(instructorId, existing.CourseId, cancellationToken);

        var updated = new Assignment
        {
            Name = assignment.Name?.Trim() ?? string.Empty,
            Description = assignment.Description?.Trim() ?? string.Empty,
            StartDate = ToUtc(assignment.StartDate),
            EndDate = ToUtc(assignment.EndDate),
            RubricId = assignment.RubricId,
        };

        Validate(updated);

        if (updated.RubricId != existing.RubricId)
        {
            // Swapping the rubric after students have submitted would invalidate any grading in progress.
            if (await unitOfWork.Submissions.AnyForAssignmentAsync(existing.Id, cancellationToken))
            {
                throw new ConflictException("The rubric cannot be changed once submissions exist.");
            }

            await ValidateRubricAsync(updated.RubricId, existing.Id, cancellationToken);
        }

        existing.Name = updated.Name;
        existing.Description = updated.Description;
        existing.StartDate = updated.StartDate;
        existing.EndDate = updated.EndDate;
        existing.RubricId = updated.RubricId;

        await SaveAsync(existing, cancellationToken);
        return existing;
    }

    /// <summary>
    /// Deletes an assignment that has no submissions.
    /// </summary>
    public async Task DeleteAsync(int instructorId, int id, CancellationToken cancellationToken = default)
    {
        var assignment = await unitOfWork.Assignments.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Assignment {id} was not found.");
        await GetOwnedCourseAsync(instructorId, assignment.CourseId, cancellationToken);

        if (await unitOfWork.Submissions.AnyForAssignmentAsync(id, cancellationToken))
        {
            throw new ConflictException("An assignment with submissions cannot be deleted.");
        }

        unitOfWork.Assignments.Remove(assignment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task GetOwnedCourseAsync(int instructorId, int courseId, CancellationToken cancellationToken)
    {
        var course = await unitOfWork.Courses.GetByIdAsync(courseId, cancellationToken)
            ?? throw new NotFoundException($"Course {courseId} was not found.");

        if (course.InstructorId != instructorId)
        {
            throw new ForbiddenException("You can only manage assignments in your own courses.");
        }
    }

    private async Task ValidateRubricAsync(int? rubricId, int? excludeAssignmentId, CancellationToken cancellationToken)
    {
        if (rubricId is null)
        {
            return;
        }

        if (!await unitOfWork.Rubrics.ExistsAsync(rubricId.Value, cancellationToken))
        {
            throw new InvalidRequestException($"Rubric {rubricId} does not exist.");
        }

        if (await unitOfWork.Assignments.IsRubricInUseAsync(rubricId.Value, excludeAssignmentId, cancellationToken))
        {
            throw new ConflictException("That rubric is already attached to another assignment.");
        }
    }

    private async Task SaveAsync(Assignment assignment, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            // Only the rubric is unique on an assignment, so this is a concurrent attach of the same rubric.
            logger.LogWarning(ex, "Concurrent rubric conflict for assignment {AssignmentId}, rubric {RubricId}", assignment.Id, assignment.RubricId);
            throw new ConflictException("That rubric is already attached to another assignment.");
        }
    }

    private static void Validate(Assignment assignment)
    {
        if (string.IsNullOrWhiteSpace(assignment.Name))
        {
            throw new InvalidRequestException("Assignment name is required.");
        }

        if (assignment.Name.Length > 200)
        {
            throw new InvalidRequestException("Assignment name cannot exceed 200 characters.");
        }

        if (assignment.EndDate <= assignment.StartDate)
        {
            throw new InvalidRequestException("The end date must be after the start date.");
        }
    }

    // Npgsql only writes timestamptz values with Kind=Utc, so unspecified values are treated as UTC.
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
