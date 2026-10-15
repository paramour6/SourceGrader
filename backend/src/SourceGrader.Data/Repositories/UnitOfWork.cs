using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

public class UnitOfWork(SourceGraderDbContext context) : IUnitOfWork
{
    public IUserRepository Users { get; } = new UserRepository(context);
    public ICourseRepository Courses { get; } = new CourseRepository(context);
    public IAssignmentRepository Assignments { get; } = new AssignmentRepository(context);
    public ISubmissionRepository Submissions { get; } = new SubmissionRepository(context);
    public IRubricRepository Rubrics { get; } = new RubricRepository(context);
    public IFeedbackRepository Feedbacks { get; } = new FeedbackRepository(context);
    public IGradedAssignmentRepository GradedAssignments { get; } = new GradedAssignmentRepository(context);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => context.SaveChangesAsync(cancellationToken);

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await action(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteInTransactionAsync<object?>(async ct =>
        {
            await action(ct);
            return null;
        }, cancellationToken);
    }
}
