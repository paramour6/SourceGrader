using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public interface ICourseService
{
    Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Course>> GetForInstructorAsync(int instructorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Course>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default);

    Task<Course> CreateAsync(Course course, CancellationToken cancellationToken = default);
    Task UpdateAsync(Course course, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enrolls a student in the course matching the given course code.
    /// </summary>
    Task<StudentCourse> JoinByCodeAsync(int studentId, string code, CancellationToken cancellationToken = default);
    Task LeaveAsync(int studentId, int courseId, CancellationToken cancellationToken = default);
}
