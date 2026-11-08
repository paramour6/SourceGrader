using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

public class CourseRepository(SourceGraderDbContext context) : Repository<Course>(context), ICourseRepository
{
    public async Task<Course?> GetWithInstructorAsync(int id, CancellationToken cancellationToken = default)
        => await Set.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<Course?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(c => c.Code == code, cancellationToken);

    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(c => c.Code == code, cancellationToken);

    public async Task<IReadOnlyList<Course>> GetByInstructorIdAsync(int instructorId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Include(c => c.Instructor).Where(c => c.InstructorId == instructorId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Course>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(c => c.Instructor)
            .Where(c => c.StudentCourses.Any(sc => sc.StudentId == studentId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default)
        => await Context.StudentCourses.AsNoTracking()
            .Where(sc => sc.CourseId == courseId)
            .Select(sc => sc.Student)
            .ToListAsync(cancellationToken);

    public async Task<bool> IsEnrolledAsync(int courseId, int studentId, CancellationToken cancellationToken = default)
        => await Context.StudentCourses.AnyAsync(sc => sc.CourseId == courseId && sc.StudentId == studentId, cancellationToken);

    public StudentCourse EnrollStudent(int courseId, int studentId)
    {
        var enrollment = new StudentCourse { CourseId = courseId, StudentId = studentId };
        Context.StudentCourses.Add(enrollment);
        return enrollment;
    }

    public async Task<bool> UnenrollStudentAsync(int courseId, int studentId, CancellationToken cancellationToken = default)
    {
        var enrollment = await Context.StudentCourses
            .FirstOrDefaultAsync(sc => sc.CourseId == courseId && sc.StudentId == studentId, cancellationToken);
        if (enrollment is null)
        {
            return false;
        }

        Context.StudentCourses.Remove(enrollment);
        return true;
    }
}
