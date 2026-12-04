using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Handles user registration, authentication, profile updates, and deletion.
/// </summary>
public class UserService(IUnitOfWork unitOfWork, IPasswordHasher<User> passwordHasher, ILogger<UserService> logger) : IUserService
{
    private const int MinPasswordLength = 8;
    private const int MaxPasswordLength = 128;

    /// <summary>
    /// Gets all users.
    /// </summary>
    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
        => await unitOfWork.Users.GetAllAsync(cancellationToken);

    /// <summary>
    /// Gets a user by id, or null if it does not exist.
    /// </summary>
    public async Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await unitOfWork.Users.GetByIdAsync(id, cancellationToken);

    /// <summary>
    /// Gets a user by username, or null if it does not exist.
    /// </summary>
    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
        => await unitOfWork.Users.GetByUsernameAsync(username.Trim(), cancellationToken);

    /// <summary>
    /// Registers a new user; the password is hashed by the service.
    /// </summary>
    public async Task<User> RegisterAsync(User user, string password, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        var newUser = new User
        {
            FirstName = user.FirstName?.Trim() ?? string.Empty,
            LastName = user.LastName?.Trim() ?? string.Empty,
            Username = user.Username?.Trim() ?? string.Empty,
            EmailAddress = NormalizeEmail(user.EmailAddress),
            Role = user.Role,
            // Department applies to instructors only and Major to students only.
            Department = user.Role == UserRole.Instructor ? NullIfBlank(user.Department) : null,
            Major = user.Role == UserRole.Student ? NullIfBlank(user.Major) : null,
        };

        ValidateProfile(newUser);
        ValidatePassword(password);

        if (await unitOfWork.Users.UsernameExistsAsync(newUser.Username, cancellationToken))
        {
            throw new ConflictException("That username is already taken.");
        }

        if (await unitOfWork.Users.EmailExistsAsync(newUser.EmailAddress, cancellationToken))
        {
            throw new ConflictException("An account with that email address already exists.");
        }

        newUser.PasswordHash = passwordHasher.HashPassword(newUser, password);
        unitOfWork.Users.Add(newUser);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            // Another request registered the same username/email between the check and the save.
            logger.LogWarning(ex, "Concurrent registration conflict for username {Username}", newUser.Username);
            throw new ConflictException("That username or email address is already in use.");
        }

        return newUser;
    }

    /// <summary>
    /// Validates a login by username or email address and returns the user (for JWT creation).
    /// </summary>
    public async Task<User> AuthenticateAsync(string usernameOrEmail, string password, CancellationToken cancellationToken = default)
    {
        const string failureMessage = "Invalid username/email or password.";

        if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrEmpty(password))
        {
            throw new UnauthorizedException(failureMessage);
        }

        var identifier = usernameOrEmail.Trim();
        var user = identifier.Contains('@')
            ? await unitOfWork.Users.GetByEmailAsync(NormalizeEmail(identifier), cancellationToken)
            : await unitOfWork.Users.GetByUsernameAsync(identifier, cancellationToken);

        // Same message for unknown user and wrong password so accounts cannot be enumerated.
        if (user is null)
        {
            throw new UnauthorizedException(failureMessage);
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedException(failureMessage);
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return user;
    }

    /// <summary>
    /// Updates profile fields (name, username, email, department/major). Role and password are not changed.
    /// </summary>
    public async Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        var existing = await unitOfWork.Users.GetByIdAsync(user.Id, cancellationToken)
            ?? throw new NotFoundException($"User {user.Id} was not found.");

        var updated = new User
        {
            FirstName = user.FirstName?.Trim() ?? string.Empty,
            LastName = user.LastName?.Trim() ?? string.Empty,
            Username = user.Username?.Trim() ?? string.Empty,
            EmailAddress = NormalizeEmail(user.EmailAddress),
            Role = existing.Role,
            Department = existing.Role == UserRole.Instructor ? NullIfBlank(user.Department) : null,
            Major = existing.Role == UserRole.Student ? NullIfBlank(user.Major) : null,
        };

        ValidateProfile(updated);

        var usernameOwner = await unitOfWork.Users.GetByUsernameAsync(updated.Username, cancellationToken);
        if (usernameOwner is not null && usernameOwner.Id != existing.Id)
        {
            throw new ConflictException("That username is already taken.");
        }

        var emailOwner = await unitOfWork.Users.GetByEmailAsync(updated.EmailAddress, cancellationToken);
        if (emailOwner is not null && emailOwner.Id != existing.Id)
        {
            throw new ConflictException("An account with that email address already exists.");
        }

        existing.FirstName = updated.FirstName;
        existing.LastName = updated.LastName;
        existing.Username = updated.Username;
        existing.EmailAddress = updated.EmailAddress;
        existing.Department = updated.Department;
        existing.Major = updated.Major;

        await SaveAsync(existing.Id, cancellationToken);
        return existing;
    }

    /// <summary>
    /// Changes a user's password after verifying the current one.
    /// </summary>
    public async Task ChangePasswordAsync(int id, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var user = await unitOfWork.Users.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User {id} was not found.");

        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword ?? string.Empty) == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedException("The current password is incorrect.");
        }

        ValidatePassword(newPassword);

        user.PasswordHash = passwordHasher.HashPassword(user, newPassword);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Deletes a user who has no courses (instructor) or submissions (student).
    /// </summary>
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await unitOfWork.Users.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"User {id} was not found.");

        if (user.Role == UserRole.Instructor && (await unitOfWork.Courses.GetByInstructorIdAsync(id, cancellationToken)).Count > 0)
        {
            throw new ConflictException("An instructor with courses cannot be deleted. Delete or reassign the courses first.");
        }

        if (user.Role == UserRole.Student && await unitOfWork.Submissions.AnyForStudentAsync(id, cancellationToken))
        {
            throw new ConflictException("A student with submissions cannot be deleted.");
        }

        if (await unitOfWork.Messages.AnyForUserAsync(id, cancellationToken))
        {
            throw new ConflictException("A user with messages cannot be deleted.");
        }

        // Enrollments are removed by cascade.
        unitOfWork.Users.Remove(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveAsync(int userId, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            logger.LogWarning(ex, "Concurrent update conflict for user {UserId}", userId);
            throw new ConflictException("That username or email address is already in use.");
        }
    }

    private static void ValidateProfile(User user)
    {
        Require(user.FirstName, "First name", 100);
        Require(user.LastName, "Last name", 100);
        Require(user.Username, "Username", 100);
        Require(user.EmailAddress, "Email address", 256);

        if (user.Username.Contains('@') || user.Username.Any(char.IsWhiteSpace))
        {
            throw new InvalidRequestException("Username cannot contain '@' or whitespace.");
        }

        if (!MailAddress.TryCreate(user.EmailAddress, out var address) || address.Address != user.EmailAddress)
        {
            throw new InvalidRequestException("Email address is not valid.");
        }

        if (!Enum.IsDefined(user.Role))
        {
            throw new InvalidRequestException("Role must be Student or Instructor.");
        }

        if (user.Department?.Length > 200 || user.Major?.Length > 200)
        {
            throw new InvalidRequestException("Department and major cannot exceed 200 characters.");
        }
    }

    private static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
        {
            throw new InvalidRequestException($"Password must be at least {MinPasswordLength} characters.");
        }

        if (password.Length > MaxPasswordLength)
        {
            throw new InvalidRequestException($"Password cannot exceed {MaxPasswordLength} characters.");
        }
    }

    private static void Require(string value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidRequestException($"{field} is required.");
        }

        if (value.Length > maxLength)
        {
            throw new InvalidRequestException($"{field} cannot exceed {maxLength} characters.");
        }
    }

    private static string NormalizeEmail(string? email) => email?.Trim().ToLowerInvariant() ?? string.Empty;

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
