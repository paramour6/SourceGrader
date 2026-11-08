using System.ComponentModel.DataAnnotations;

namespace SourceGrader.Api.Auth;

/// <summary>
/// Stores options for JWTs.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32)]
    public string Key { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>How long a token stays valid.</summary>
    [Range(1, 10080)]
    public int ExpiryMinutes { get; set; } = 60;
}
