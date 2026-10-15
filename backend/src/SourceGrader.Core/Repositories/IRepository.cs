namespace SourceGrader.Core.Repositories;

/// <summary>
/// Generic data access operations shared by all repositories. Add, update, and remove only track changes, so
/// call <see cref="IUnitOfWork.SaveChangesAsync"/> to save them.
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    void Add(T entity);
    void Update(T entity);
    void Remove(T entity);
}
