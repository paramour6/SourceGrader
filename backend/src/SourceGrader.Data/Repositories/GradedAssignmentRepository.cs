using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

public class GradedAssignmentRepository(SourceGraderDbContext context) : Repository<GradedAssignment>(context), IGradedAssignmentRepository
{
    public async Task<GradedAssignment?> GetBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default)
        => await Set
            .Include(g => g.GradedAssignmentCriterias)
                .ThenInclude(gac => gac.GradedCriteria)
                    .ThenInclude(gc => gc.RubricCriteria)
            .FirstOrDefaultAsync(g => g.SubmissionId == submissionId, cancellationToken);

    public async Task<IReadOnlyList<GradedAssignment>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Where(g => g.Submission.AssignmentId == assignmentId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GradedAssignment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(g => g.Submission)
            .Where(g => g.Submission.StudentId == studentId)
            .OrderByDescending(g => g.Date)
            .ToListAsync(cancellationToken);

    public void AddGradedCriteria(IEnumerable<GradedCriteria> gradedCriteria)
        => Context.GradedCriterias.AddRange(gradedCriteria);

    public GradedAssignmentCriteria LinkCriteria(int gradedAssignmentId, int gradedCriteriaId)
    {
        var link = new GradedAssignmentCriteria { GradedAssignmentId = gradedAssignmentId, GradedCriteriaId = gradedCriteriaId };
        Context.GradedAssignmentCriterias.Add(link);
        return link;
    }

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
