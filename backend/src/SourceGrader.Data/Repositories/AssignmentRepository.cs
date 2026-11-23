using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the assignment repository.
/// </summary>
public class AssignmentRepository(SourceGraderDbContext context) : Repository<Assignment>(context), IAssignmentRepository
{
    /// <summary>
    /// Gets an assignment with its course and rubric (including criteria) loaded.
    /// </summary>
    public async Task<Assignment?> GetWithRubricAsync(int id, CancellationToken cancellationToken = default)
        => await Set
            .Include(a => a.Course)
            .Include(a => a.Rubric)
                .ThenInclude(r => r!.Criteria)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    /// <summary>
    /// Gets the assignments of a course ordered by end date.
    /// </summary>
    public async Task<IReadOnlyList<Assignment>> GetByCourseIdAsync(int courseId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Where(a => a.CourseId == courseId).OrderBy(a => a.EndDate).ToListAsync(cancellationToken);

    /// <summary>
    /// Gets the assignments of the courses a student is enrolled in, ordered by end date.
    /// </summary>
    public async Task<IReadOnlyList<Assignment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Where(a => a.Course.StudentCourses.Any(sc => sc.StudentId == studentId))
            .OrderBy(a => a.EndDate)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Gets assignments whose end date has passed, optionally filtered by course and/or instructor.
    /// </summary>
    public async Task<IReadOnlyList<Assignment>> GetEndedAsync(int? courseId = null, int? instructorId = null, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var query = Set.AsNoTracking().Where(a => a.EndDate <= now);
        if (courseId is not null)
        {
            query = query.Where(a => a.CourseId == courseId);
        }

        if (instructorId is not null)
        {
            query = query.Where(a => a.Course.InstructorId == instructorId);
        }

        return await query.OrderBy(a => a.EndDate).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Whether the rubric is already attached to a different assignment.
    /// </summary>
    public async Task<bool> IsRubricInUseAsync(int rubricId, int? excludeAssignmentId = null, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(a => a.RubricId == rubricId && a.Id != excludeAssignmentId, cancellationToken);
}
