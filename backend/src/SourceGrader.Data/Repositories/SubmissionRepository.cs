using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the submission repository.
/// </summary>
public class SubmissionRepository(SourceGraderDbContext context) : Repository<Submission>(context), ISubmissionRepository
{
    /// <summary>
    /// Gets the student's submission for an assignment.
    /// </summary>
    public async Task<Submission?> GetByStudentAndAssignmentAsync(int studentId, int assignmentId, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(s => s.StudentId == studentId && s.AssignmentId == assignmentId, cancellationToken);

    /// <summary>
    /// Gets all submissions for an assignment with their students, oldest first.
    /// </summary>
    public async Task<IReadOnlyList<Submission>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(s => s.Student)
            .Where(s => s.AssignmentId == assignmentId)
            .OrderBy(s => s.Date)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Gets all submissions made by a student with their assignments, newest first.
    /// </summary>
    public async Task<IReadOnlyList<Submission>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(s => s.Assignment)
            .Where(s => s.StudentId == studentId)
            .OrderByDescending(s => s.Date)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Whether any submission exists for the assignment.
    /// </summary>
    public async Task<bool> AnyForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(s => s.AssignmentId == assignmentId, cancellationToken);

    /// <summary>
    /// Whether the student has made any submission.
    /// </summary>
    public async Task<bool> AnyForStudentAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(s => s.StudentId == studentId, cancellationToken);
}
