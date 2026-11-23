using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// Base EF Core repository providing the generic data access operations.
/// </summary>
public abstract class Repository<T>(SourceGraderDbContext context) : IRepository<T> where T : class
{
    /// <summary>
    /// The database context shared by the repositories.
    /// </summary>
    protected SourceGraderDbContext Context { get; } = context;

    /// <summary>
    /// The set of entities this repository operates on.
    /// </summary>
    protected DbSet<T> Set => Context.Set<T>();

    /// <summary>
    /// Gets an entity by its ID, or null if it does not exist.
    /// </summary>
    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await Set.FindAsync([id], cancellationToken);

    /// <summary>
    /// Gets all entities without tracking them.
    /// </summary>
    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().ToListAsync(cancellationToken);

    /// <summary>
    /// Whether an entity with the ID exists.
    /// </summary>
    public virtual async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => await GetByIdAsync(id, cancellationToken) is not null;

    /// <summary>
    /// Tracks a new entity for insertion.
    /// </summary>
    public virtual void Add(T entity) => Set.Add(entity);

    /// <summary>
    /// Tracks an entity as modified.
    /// </summary>
    public virtual void Update(T entity) => Set.Update(entity);

    /// <summary>
    /// Tracks an entity for removal.
    /// </summary>
    public virtual void Remove(T entity) => Set.Remove(entity);
}
