using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

/// <summary>
/// Grading data. The grading flow inserts GradedCriteria first, then the
/// GradedAssignment, then links them using IUnitOfWork.ExecuteInTransactionAsync
/// with a save between steps so the generated IDs are available.
/// </summary>
public interface IGradedAssignmentRepository : IRepository<GradedAssignment>
{
    /// <summary>
    /// Gets the grade for a submission with its graded criteria loaded.
    /// </summary>
    Task<GradedAssignment?> GetBySubmissionIdAsync(int submissionId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Gets the grades of all submissions for an assignment.
    /// </summary>
    Task<IReadOnlyList<GradedAssignment>> GetByAssignmentIdAsync(int assignmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the grades a student has received.
    /// </summary>
    Task<IReadOnlyList<GradedAssignment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracks the graded criteria for insertion.
    /// </summary>
    void AddGradedCriteria(IEnumerable<GradedCriteria> gradedCriteria);

    /// <summary>
    /// Tracks a link between a graded criteria and a graded assignment.
    /// </summary>
    GradedAssignmentCriteria LinkCriteria(int gradedAssignmentId, int gradedCriteriaId);

    /// <summary>
    /// Removes the grade together with its graded criteria.
    /// </summary>
    Task RemoveGradeAsync(GradedAssignment gradedAssignment, CancellationToken cancellationToken = default);
}
