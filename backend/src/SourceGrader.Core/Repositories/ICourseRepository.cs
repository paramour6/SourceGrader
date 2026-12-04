using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

/// <summary>
/// Data access for courses and their enrollments.
/// </summary>
public interface ICourseRepository : IRepository<Course>
{
    /// <summary>
    /// Gets a course with its instructor.
    /// </summary>
    Task<Course?> GetWithInstructorAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a course by its unique join code.
    /// </summary>
    Task<Course?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether a course with the join code already exists.
    /// </summary>
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the courses taught by an instructor.
    /// </summary>
    Task<IReadOnlyList<Course>> GetByInstructorIdAsync(int instructorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the courses a student is enrolled in.
    /// </summary>
    Task<IReadOnlyList<Course>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the students enrolled in a course.
    /// </summary>
    Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the people the user may message: the instructors of a student's courses, or the students of an instructor's courses.
    /// </summary>
    Task<IReadOnlyList<User>> GetContactsAsync(int userId, UserRole role, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the student is enrolled in at least one course taught by the instructor.
    /// </summary>
    Task<bool> ShareCourseAsync(int studentId, int instructorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the student is enrolled in the course.
    Task<bool> IsEnrolledAsync(int courseId, int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracks a new enrollment of the student in the course.
    /// </summary>
    StudentCourse EnrollStudent(int courseId, int studentId);

    /// <summary>
    /// Marks the enrollment for removal. Returns false if the student is not enrolled.
    /// </summary>
    Task<bool> UnenrollStudentAsync(int courseId, int studentId, CancellationToken cancellationToken = default);
}
