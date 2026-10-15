using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <remarks>
/// Business-rule failures are thrown as <see cref="Exceptions.ServiceException"/> subclasses.
/// Returned entities include <see cref="User.PasswordHash"/>; strip it when mapping to DTOs.
/// </remarks>
public interface IUserService
{
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new user; <paramref name="password"/> is hashed by the service.
    /// </summary>
    Task<User> RegisterAsync(User user, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a login by username or email address and returns the user (for JWT creation).
    /// </summary>
    Task<User> AuthenticateAsync(string usernameOrEmail, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates profile fields (name, username, email, department/major). Role and password are not changed.
    /// </summary>
    Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(int id, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a user who has no courses (instructor) or submissions (student).
    /// </summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
