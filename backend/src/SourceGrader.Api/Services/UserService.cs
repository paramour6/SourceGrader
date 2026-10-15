using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

public class UserService : IUserService
{
    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<User> RegisterAsync(User user, string password, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task UpdateAsync(User user, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
