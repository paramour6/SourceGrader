namespace SourceGrader.Core.Repositories;

/// <summary>
/// Groups the repositories over one shared unit of work. Repositories only track changes, so
/// nothing is persisted until SaveChangesAsync is called.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// The user repository.
    /// </summary>
    IUserRepository Users { get; }

    /// <summary>
    /// The course repository.
    /// </summary>
    ICourseRepository Courses { get; }

    /// <summary>
    /// The assignment repository.
    /// </summary>
    IAssignmentRepository Assignments { get; }

    /// <summary>
    /// The submission repository.
    /// </summary>
    ISubmissionRepository Submissions { get; }

    /// <summary>
    /// The rubric repository.
    /// </summary>
    IRubricRepository Rubrics { get; }

    /// <summary>
    /// The feedback repository.
    /// </summary>
    IFeedbackRepository Feedbacks { get; }

    /// <summary>
    /// The graded assignment repository.
    /// </summary>
    IGradedAssignmentRepository GradedAssignments { get; }

    /// <summary>
    /// The message repository.
    /// </summary>
    IMessageRepository Messages { get; }

    /// <summary>
    /// Saves all tracked changes and returns the number of affected rows.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs action in a database transaction; commits if it completes, rolls back if it throws.
    /// The action may call SaveChangesAsync multiple times.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs action in a database transaction without a return value.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
