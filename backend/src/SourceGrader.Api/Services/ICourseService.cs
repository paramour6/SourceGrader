using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <remarks>
/// Instructor-only operations take the acting <c>instructorId</c> and throw
/// <see cref="Exceptions.ForbiddenException"/> if the course belongs to someone else.
/// </remarks>
public interface ICourseService
{
    /// <summary>
    /// Gets a course for a signed in user.
    /// Throws a NotFoundException if it does not exist and
    /// a ForbiddenException if the user has no access to it.
    /// </summary>
    Task<Course> GetForUserAsync(int userId, int courseId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Course>> GetForInstructorAsync(int instructorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Course>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a course. A unique join code is generated if the course code is blank.
    /// </summary>
    Task<Course> CreateAsync(Course course, CancellationToken cancellationToken = default);
    Task<Course> UpdateAsync(int instructorId, Course course, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a course (and its enrollments). Courses that still have assignments cannot be deleted.
    /// </summary>
    Task DeleteAsync(int instructorId, int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enrolls a student in the course matching the given course code.
    /// </summary>
    Task<StudentCourse> JoinByCodeAsync(int studentId, string code, CancellationToken cancellationToken = default);
    Task LeaveAsync(int studentId, int courseId, CancellationToken cancellationToken = default);
}
