using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

public class UserRepository(SourceGraderDbContext context) : Repository<User>(context), IUserRepository
{
    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

    public async Task<User?> GetByEmailAsync(string emailAddress, CancellationToken cancellationToken = default)
        => await Set.FirstOrDefaultAsync(u => u.EmailAddress == emailAddress, cancellationToken);

    public async Task<IReadOnlyList<User>> GetByRoleAsync(UserRole role, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Where(u => u.Role == role).ToListAsync(cancellationToken);

    public async Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(u => u.Username == username, cancellationToken);

    public async Task<bool> EmailExistsAsync(string emailAddress, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(u => u.EmailAddress == emailAddress, cancellationToken);
}
