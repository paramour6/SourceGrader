using System.ComponentModel.DataAnnotations;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Dtos;

/// <summary>Public view of a user; never includes the password hash.</summary>
public record UserDto(
    int Id,
    string FirstName,
    string LastName,
    string Username,
    string EmailAddress,
    UserRole Role,
    string? Department,
    string? Major);

public class UpdateProfileRequest
{
    [Required] public string FirstName { get; set; } = string.Empty;
    [Required] public string LastName { get; set; } = string.Empty;
    [Required] public string Username { get; set; } = string.Empty;
    [Required] public string EmailAddress { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? Major { get; set; }
}

public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = string.Empty;
    [Required] public string NewPassword { get; set; } = string.Empty;
}

public static class UserMapper
{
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
