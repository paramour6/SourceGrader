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
        => await Set
            .Include(s => s.Files)
            .Include(s => s.GradedAssignment)
            .FirstOrDefaultAsync(s => s.StudentId == studentId && s.AssignmentId == assignmentId, cancellationToken);

    /// <summary>
    /// Gets all submissions for an assignment with their students, oldest first.
    /// </summary>
    public async Task<IReadOnlyList<Submission>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(s => s.Student)
            .Include(s => s.Files)
            .Include(s => s.GradedAssignment)
            .Where(s => s.AssignmentId == assignmentId)
            .OrderBy(s => s.Date)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Gets all submissions made by a student with their assignments, newest first.
    /// </summary>
    public async Task<IReadOnlyList<Submission>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(s => s.Assignment)
            .Include(s => s.Files)
            .Include(s => s.GradedAssignment)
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
    /// <summary>
    /// Gets a submission (read-only) with its student, assignment and course, files, grade, and feedback loaded.
    /// </summary>
    public async Task<Submission?> GetWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().AsSplitQuery()
            .Include(s => s.Student)
            .Include(s => s.Assignment).ThenInclude(a => a.Course)
            .Include(s => s.Files)
            .Include(s => s.GradedAssignment!)
                .ThenInclude(g => g.GradedAssignmentCriterias)
                    .ThenInclude(gac => gac.GradedCriteria)
                        .ThenInclude(gc => gc.RubricCriteria)
            .Include(s => s.SubmissionFeedbacks).ThenInclude(sf => sf.Feedback)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    /// <summary>
    /// Tracks uploaded files for removal.
    /// </summary>
    public void RemoveFiles(IEnumerable<SubmissionFile> files) => Context.SubmissionFiles.RemoveRange(files);

    /// <summary>
    /// Whether the student has made any submission.
    /// </summary>
    public async Task<bool> AnyForStudentAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(s => s.StudentId == studentId, cancellationToken);
}
