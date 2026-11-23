namespace SourceGrader.Core.Repositories;

/// <summary>
/// Generic data access operations shared by all repositories. Add, update, and remove only track changes, so
/// call SaveChangesAsync to save them.
/// </summary>
public interface IRepository<T> where T : class
{
    /// <summary>
    /// Gets an entity by its ID, or null if it does not exist.
    /// </summary>
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all entities.
    /// </summary>
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether an entity with the ID exists.
    /// </summary>
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracks a new entity for insertion.
    /// </summary>
    void Add(T entity);

    /// <summary>
    /// Tracks an entity as modified.
    /// </summary>
    void Update(T entity);

    /// <summary>
    /// Tracks an entity for removal.
    /// </summary>
    void Remove(T entity);
}
