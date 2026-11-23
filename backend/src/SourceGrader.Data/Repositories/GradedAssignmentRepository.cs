using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the graded assignment repository.
/// </summary>
public class GradedAssignmentRepository(SourceGraderDbContext context) : Repository<GradedAssignment>(context), IGradedAssignmentRepository
{
    /// <summary>
    /// Gets the grade for a submission with its graded criteria loaded.
    /// </summary>
    public async Task<GradedAssignment?> GetBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default)
        => await Set
            .Include(g => g.GradedAssignmentCriterias)
                .ThenInclude(gac => gac.GradedCriteria)
                    .ThenInclude(gc => gc.RubricCriteria)
            .FirstOrDefaultAsync(g => g.SubmissionId == submissionId, cancellationToken);

    /// <summary>
    /// Gets the grades of all submissions for an assignment.
    /// </summary>
    public async Task<IReadOnlyList<GradedAssignment>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Where(g => g.Submission.AssignmentId == assignmentId)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Gets the grades a student has received, newest first.
    /// </summary>
    public async Task<IReadOnlyList<GradedAssignment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(g => g.Submission)
            .Where(g => g.Submission.StudentId == studentId)
            .OrderByDescending(g => g.Date)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Tracks the graded criteria for insertion.
    /// </summary>
    public void AddGradedCriteria(IEnumerable<GradedCriteria> gradedCriteria)
        => Context.GradedCriterias.AddRange(gradedCriteria);

    /// <summary>
    /// Tracks a link between a graded criteria and a graded assignment.
    /// </summary>
    public GradedAssignmentCriteria LinkCriteria(int gradedAssignmentId, int gradedCriteriaId)
    {
        var link = new GradedAssignmentCriteria { GradedAssignmentId = gradedAssignmentId, GradedCriteriaId = gradedCriteriaId };
        Context.GradedAssignmentCriterias.Add(link);
        return link;
    }

    /// <summary>
    /// Removes the grade together with its graded criteria.
    /// </summary>
    // Deleting the grade cascades the links only, so the graded criteria are removed explicitly.
    public async Task RemoveGradeAsync(GradedAssignment gradedAssignment, CancellationToken cancellationToken = default)
    {
        var criteria = await Context.GradedAssignmentCriterias
            .Where(gac => gac.GradedAssignmentId == gradedAssignment.Id)
            .Select(gac => gac.GradedCriteria)
            .ToListAsync(cancellationToken);

        Context.GradedCriterias.RemoveRange(criteria);
        Set.Remove(gradedAssignment);
    }
}
