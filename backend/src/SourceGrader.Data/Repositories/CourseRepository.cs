using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the course repository.
/// </summary>
public class CourseRepository(SourceGraderDbContext context) : Repository<Course>(context), ICourseRepository
{
    /// <summary>
    /// Gets a course with its instructor.
    /// </summary>
    public async Task<Course?> GetWithInstructorAsync(int id, CancellationToken cancellationToken = default)
        => await Set.Include(c => c.Instructor).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <summary>
    /// Gets a course by its unique join code.
    /// </summary>
    public async Task<Course?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(c => c.Code == code, cancellationToken);

    /// <summary>
    /// Whether a course with the join code already exists.
    /// </summary>
    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(c => c.Code == code, cancellationToken);

    /// <summary>
    /// Gets the courses taught by an instructor.
    /// </summary>
    public async Task<IReadOnlyList<Course>> GetByInstructorIdAsync(int instructorId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Include(c => c.Instructor).Where(c => c.InstructorId == instructorId).ToListAsync(cancellationToken);

    /// <summary>
    /// Gets the courses a student is enrolled in.
    /// </summary>
    public async Task<IReadOnlyList<Course>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(c => c.Instructor)
            .Where(c => c.StudentCourses.Any(sc => sc.StudentId == studentId))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Gets the students enrolled in a course.
    /// </summary>
    public async Task<IReadOnlyList<User>> GetStudentsAsync(int courseId, CancellationToken cancellationToken = default)
        => await Context.StudentCourses.AsNoTracking()
            .Where(sc => sc.CourseId == courseId)
            .Select(sc => sc.Student)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Whether the student is enrolled in the course.
    /// </summary>
    public async Task<bool> IsEnrolledAsync(int courseId, int studentId, CancellationToken cancellationToken = default)
        => await Context.StudentCourses.AnyAsync(sc => sc.CourseId == courseId && sc.StudentId == studentId, cancellationToken);

    /// <summary>
    /// Tracks a new enrollment of the student in the course.
    /// </summary>
    public StudentCourse EnrollStudent(int courseId, int studentId)
    {
        var enrollment = new StudentCourse { CourseId = courseId, StudentId = studentId };
        Context.StudentCourses.Add(enrollment);
        return enrollment;
    }

    /// <summary>
    /// Marks the enrollment for removal. Returns false if the student is not enrolled.
    /// </summary>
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
