using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Business operations for courses and enrollments.
/// </summary>
/// <remarks>
/// Instructor-only operations take the acting <c>instructorId</c> and throw
/// ForbiddenException if the course belongs to someone else.
/// </remarks>
public interface ICourseService
{
    /// <summary>
    /// Gets a course for a signed in user.
    /// Throws a NotFoundException if it does not exist and
    /// a ForbiddenException if the user has no access to it.
    /// </summary>
    Task<Course> GetForUserAsync(int userId, int courseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all courses.
    /// </summary>
    Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a course by id, or null if it does not exist.
    /// </summary>
    Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the courses taught by an instructor.
    /// </summary>
    Task<IReadOnlyList<Course>> GetForInstructorAsync(int instructorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the courses a student is enrolled in.
    /// </summary>
    Task<IReadOnlyList<Course>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the students enrolled in a course.
    /// </summary>
    Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a course. A unique join code is generated if the course code is blank.
    /// </summary>
    Task<Course> CreateAsync(Course course, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a course owned by the instructor.
    /// </summary>
    Task<Course> UpdateAsync(int instructorId, Course course, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a course (and its enrollments). Courses that still have assignments cannot be deleted.
    /// </summary>
    Task DeleteAsync(int instructorId, int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enrolls a student in the course matching the given course code.
    /// </summary>
    Task<StudentCourse> JoinByCodeAsync(int studentId, string code, CancellationToken cancellationToken = default);
    /// <summary>
    /// Removes a student's enrollment from a course.
    /// </summary>
    Task LeaveAsync(int studentId, int courseId, CancellationToken cancellationToken = default);
}
