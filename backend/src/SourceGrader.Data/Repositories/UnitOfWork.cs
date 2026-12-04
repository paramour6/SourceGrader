using Microsoft.EntityFrameworkCore;
using Npgsql;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the unit of work, sharing one database context across the repositories.
/// </summary>
public class UnitOfWork(SourceGraderDbContext context) : IUnitOfWork
{
    /// <summary>
    /// The user repository.
    /// </summary>
    public IUserRepository Users { get; } = new UserRepository(context);

    /// <summary>
    /// The course repository.
    /// </summary>
    public ICourseRepository Courses { get; } = new CourseRepository(context);

    /// <summary>
    /// The assignment repository.
    /// </summary>
    public IAssignmentRepository Assignments { get; } = new AssignmentRepository(context);

    /// <summary>
    /// The submission repository.
    /// </summary>
    public ISubmissionRepository Submissions { get; } = new SubmissionRepository(context);

    /// <summary>
    /// The rubric repository.
    /// </summary>
    public IRubricRepository Rubrics { get; } = new RubricRepository(context);

    /// <summary>
    /// The feedback repository.
    /// </summary>
    public IFeedbackRepository Feedbacks { get; } = new FeedbackRepository(context);

    /// <summary>
    /// The graded assignment repository.
    /// </summary>
    public IGradedAssignmentRepository GradedAssignments { get; } = new GradedAssignmentRepository(context);

    /// <summary>
    /// The message repository.
    /// </summary>
    public IMessageRepository Messages { get; } = new MessageRepository(context);

    /// <summary>
    /// Saves all tracked changes, translating unique violations into UniqueConstraintViolationException.
    /// </summary>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            throw new UniqueConstraintViolationException(pg.ConstraintName, ex);
        }
    }

    /// <summary>
    /// Runs action in a database transaction and returns its result; commits on success.
    /// </summary>
    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await action(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// Runs action in a database transaction without a return value.
    /// </summary>
    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteInTransactionAsync<object?>(async ct =>
        {
            await action(ct);
            return null;
        }, cancellationToken);
    }
}
