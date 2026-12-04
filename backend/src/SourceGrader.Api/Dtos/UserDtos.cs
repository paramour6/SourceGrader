using System.ComponentModel.DataAnnotations;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Dtos;

/// <summary>
/// Public view of a user; never includes the password hash.
/// </summary>
public record UserDto(
    int Id,
    string FirstName,
    string LastName,
    string Username,
    string EmailAddress,
    UserRole Role,
    string? Department,
    string? Major);

/// <summary>
/// Request body for updating the signed-in user's profile.
/// </summary>
public class UpdateProfileRequest
{
    /// <summary>
    /// The user's first name.
    /// </summary>
    [Required] public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// The user's last name.
    /// </summary>
    [Required] public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// The user's unique username.
    /// </summary>
    [Required] public string Username { get; set; } = string.Empty;

    /// <summary>
    /// The user's email address.
    /// </summary>
    [Required] public string EmailAddress { get; set; } = string.Empty;

    /// <summary>
    /// Instructors only; ignored for students.
    /// </summary>
    public string? Department { get; set; }

    /// <summary>
    /// Students only; ignored for instructors.
    /// </summary>
    public string? Major { get; set; }
}

/// <summary>
/// Request body for changing the signed-in user's password.
/// </summary>
public class ChangePasswordRequest
{
    /// <summary>
    /// The user's current password, used for verification.
    /// </summary>
    [Required] public string CurrentPassword { get; set; } = string.Empty;

    /// <summary>
    /// The new password to set.
    /// </summary>
    [Required] public string NewPassword { get; set; } = string.Empty;
}

/// <summary>
/// Maps user entities to DTOs.
/// </summary>
public static class UserMapper
{
    /// <summary>
    /// Maps a user to a DTO without the password hash.
    /// </summary>
    public static UserDto ToDto(this User user) => new(
        user.Id,
        user.FirstName,
        user.LastName,
        user.Username,
        user.EmailAddress,
        user.Role,
        user.Department,
        user.Major);
}
