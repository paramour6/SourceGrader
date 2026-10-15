namespace SourceGrader.Core.Repositories;

/// <summary>
/// Groups the repositories over one shared unit of work. Repositories only track changes, so
/// nothing is persisted until <see cref="SaveChangesAsync"/> is called.
/// </summary>
public interface IUnitOfWork
{
    IUserRepository Users { get; }
    ICourseRepository Courses { get; }
    IAssignmentRepository Assignments { get; }
    ISubmissionRepository Submissions { get; }
    IRubricRepository Rubrics { get; }
    IFeedbackRepository Feedbacks { get; }
    IGradedAssignmentRepository GradedAssignments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <paramref name="action"/> in a database transaction; commits if it completes, rolls back if it throws.
    /// The action may call <see cref="SaveChangesAsync"/> multiple times.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
