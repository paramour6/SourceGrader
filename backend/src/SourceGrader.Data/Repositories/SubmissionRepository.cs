using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

public class SubmissionRepository(SourceGraderDbContext context) : Repository<Submission>(context), ISubmissionRepository
{
    public async Task<Submission?> GetByStudentAndAssignmentAsync(int studentId, int assignmentId, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(s => s.StudentId == studentId && s.AssignmentId == assignmentId, cancellationToken);

    public async Task<IReadOnlyList<Submission>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(s => s.Student)
            .Where(s => s.AssignmentId == assignmentId)
            .OrderBy(s => s.Date)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Submission>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(s => s.Assignment)
            .Where(s => s.StudentId == studentId)
            .OrderByDescending(s => s.Date)
            .ToListAsync(cancellationToken);

    public async Task<bool> AnyForAssignmentAsync(int assignmentId, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(s => s.AssignmentId == assignmentId, cancellationToken);

    public async Task<bool> AnyForStudentAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(s => s.StudentId == studentId, cancellationToken);
}
