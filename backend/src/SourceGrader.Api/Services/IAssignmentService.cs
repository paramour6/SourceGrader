using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <remarks>
/// Instructor-only operations take the acting <c>instructorId</c> and throw
/// <see cref="Exceptions.ForbiddenException"/> if the course belongs to someone else.
/// Dates are normalized to UTC.
/// </remarks>
public interface IAssignmentService
{
    Task<Assignment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Assignment>> GetForCourseAsync(int courseId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Assignment>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the instructor's assignments past their end date that are ready for review, optionally for one course.
    /// </summary>
    Task<IReadOnlyList<Assignment>> GetReadyForReviewAsync(int instructorId, int? courseId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an assignment in <see cref="Assignment.CourseId"/>. The end date must be after the start date.
    /// </summary>
    Task<Assignment> CreateAsync(int instructorId, Assignment assignment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates name, description, dates and rubric. The course cannot be changed.
    /// </summary>
    Task<Assignment> UpdateAsync(int instructorId, Assignment assignment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an assignment that has no submissions.
    /// </summary>
    Task DeleteAsync(int instructorId, int id, CancellationToken cancellationToken = default);
}
