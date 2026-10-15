using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public class CourseService : ICourseService
{
    public Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<Course>> GetForInstructorAsync(int instructorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<Course>> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<Course> CreateAsync(Course course, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task UpdateAsync(Course course, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<StudentCourse> JoinByCodeAsync(int studentId, string code, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task LeaveAsync(int studentId, int courseId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
