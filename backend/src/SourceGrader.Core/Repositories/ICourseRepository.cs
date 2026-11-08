using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

public interface ICourseRepository : IRepository<Course>
{
    /// <summary>
    /// Gets a course with its instructor.
    /// </summary>
    Task<Course?> GetWithInstructorAsync(int id, CancellationToken cancellationToken = default);
    Task<Course?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Course>> GetByInstructorIdAsync(int instructorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Course>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default);

    Task<bool> IsEnrolledAsync(int courseId, int studentId, CancellationToken cancellationToken = default);
    StudentCourse EnrollStudent(int courseId, int studentId);

    /// <summary>
    /// Marks the enrollment for removal. Returns false if the student is not enrolled.
    /// </summary>
    Task<bool> UnenrollStudentAsync(int courseId, int studentId, CancellationToken cancellationToken = default);
}
