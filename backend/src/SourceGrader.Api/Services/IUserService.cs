using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Business operations for user accounts.
/// </summary>
/// <remarks>
/// Business-rule failures are thrown as ServiceException subclasses.
/// Returned entities include User.PasswordHash; strip it when mapping to DTOs.
/// </remarks>
public interface IUserService
{
    /// <summary>
    /// Gets all users.
    /// </summary>
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a user by id, or null if it does not exist.
    /// </summary>
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a user by username, or null if it does not exist.
    /// </summary>
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new user; the password is hashed by the service.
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

    /// <summary>
    /// Changes a user's password after verifying the current one.
    /// </summary>
    Task ChangePasswordAsync(int id, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a user who has no courses (instructor) or submissions (student).
    /// </summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
