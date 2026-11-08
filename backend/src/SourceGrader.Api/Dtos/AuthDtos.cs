using System.ComponentModel.DataAnnotations;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Dtos;

public class RegisterRequest
{
    [Required] public string FirstName { get; set; } = string.Empty;
    [Required] public string LastName { get; set; } = string.Empty;
    [Required] public string Username { get; set; } = string.Empty;
    [Required] public string EmailAddress { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;

    /// <summary>"Student" or "Instructor".</summary>
    [Required] public UserRole? Role { get; set; }

    /// <summary>Instructors only; ignored for students.</summary>
    public string? Department { get; set; }

    /// <summary>Students only; ignored for instructors.</summary>
    public string? Major { get; set; }
}

public class LoginRequest
{
    /// <summary>Username (an email address is also accepted).</summary>
    [Required] public string Username { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public record LoginResponse(string Token, DateTime ExpiresAtUtc, UserDto User);
