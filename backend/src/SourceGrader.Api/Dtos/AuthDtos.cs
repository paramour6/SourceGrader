using System.ComponentModel.DataAnnotations;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Dtos;

/// <summary>
/// Request body for creating a student or instructor account.
/// </summary>
public class RegisterRequest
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
    /// The desired unique username.
    /// </summary>
    [Required] public string Username { get; set; } = string.Empty;

    /// <summary>
    /// The user's email address.
    /// </summary>
    [Required] public string EmailAddress { get; set; } = string.Empty;

    /// <summary>
    /// The plain-text password, hashed by the service.
    /// </summary>
    [Required] public string Password { get; set; } = string.Empty;

    /// <summary>
    /// "Student" or "Instructor".
    /// </summary>
    [Required] public UserRole? Role { get; set; }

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
/// Request body for logging in with a username and password.
/// </summary>
public class LoginRequest
{
    /// <summary>
    /// Username (an email address is also accepted).
    /// </summary>
    [Required] public string Username { get; set; } = string.Empty;

    /// <summary>
    /// The plain-text password.
    /// </summary>
    [Required] public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Response to a successful login: the JWT (Token), its UTC expiry (ExpiresAtUtc), and the signed-in user (User).
/// </summary>
public record LoginResponse(string Token, DateTime ExpiresAtUtc, UserDto User);
