using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

/// <summary>
/// Grading data. The grading flow inserts <see cref="GradedCriteria"/> first, then the
/// <see cref="GradedAssignment"/>, then links them using <see cref="IUnitOfWork.ExecuteInTransactionAsync{T}"/>
/// with a save between steps so the generated IDs are available.
/// </summary>
public interface IGradedAssignmentRepository : IRepository<GradedAssignment>
{
    /// <summary>
    /// Gets the grade for a submission with its graded criteria loaded.
    /// </summary>
    Task<GradedAssignment?> GetBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GradedAssignment>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GradedAssignment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);

    void AddGradedCriteria(IEnumerable<GradedCriteria> gradedCriteria);
    GradedAssignmentCriteria LinkCriteria(int gradedAssignmentId, int gradedCriteriaId);

    /// <summary>
    /// Removes the grade together with its graded criteria.
    /// </summary>
    Task RemoveGradeAsync(GradedAssignment gradedAssignment, CancellationToken cancellationToken = default);
}
