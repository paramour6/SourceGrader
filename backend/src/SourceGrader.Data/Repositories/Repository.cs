using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

public abstract class Repository<T>(SourceGraderDbContext context) : IRepository<T> where T : class
{
    protected SourceGraderDbContext Context { get; } = context;
    protected DbSet<T> Set => Context.Set<T>();

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await Set.FindAsync([id], cancellationToken);

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().ToListAsync(cancellationToken);

    public virtual async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => await GetByIdAsync(id, cancellationToken) is not null;

    public virtual void Add(T entity) => Set.Add(entity);

    public virtual void Update(T entity) => Set.Update(entity);

    public virtual void Remove(T entity) => Set.Remove(entity);
}
