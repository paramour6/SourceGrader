namespace SourceGrader.Core.Repositories;

/// <summary>
/// Thrown by <see cref="IUnitOfWork.SaveChangesAsync"/> when a unique constraint or index is violated.
/// </summary>
public class UniqueConstraintViolationException(string? constraintName, Exception innerException)
    : Exception($"Unique constraint violated: {constraintName}", innerException)
{
    public string? ConstraintName { get; } = constraintName;
}
