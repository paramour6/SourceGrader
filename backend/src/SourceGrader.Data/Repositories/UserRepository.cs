using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the user repository.
/// </summary>
public class UserRepository(SourceGraderDbContext context) : Repository<User>(context), IUserRepository
{
    /// <summary>
    /// Gets a user by username.
    /// </summary>
    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

    /// <summary>
    /// Gets a user by email address.
    /// </summary>
    public async Task<User?> GetByEmailAsync(string emailAddress, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(u => u.EmailAddress == emailAddress, cancellationToken);

    /// <summary>
    /// Gets all users with the role.
    /// </summary>
    public async Task<IReadOnlyList<User>> GetByRoleAsync(UserRole role, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Where(u => u.Role == role).ToListAsync(cancellationToken);

    /// <summary>
    /// Whether the username is already taken.
    /// </summary>
    public async Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(u => u.Username == username, cancellationToken);

    /// <summary>
    /// Whether the email address is already taken.
    /// </summary>
    public async Task<bool> EmailExistsAsync(string emailAddress, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(u => u.EmailAddress == emailAddress, cancellationToken);
}
