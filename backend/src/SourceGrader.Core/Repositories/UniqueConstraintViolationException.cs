namespace SourceGrader.Core.Repositories;

/// <summary>
/// Thrown by SaveChangesAsync when a unique constraint or index is violated.
/// </summary>
public class UniqueConstraintViolationException(string? constraintName, Exception innerException)
    : Exception($"Unique constraint violated: {constraintName}", innerException)
{
    /// <summary>
    /// The name of the violated constraint or index, if known.
    /// </summary>
    public string? ConstraintName { get; } = constraintName;
}
