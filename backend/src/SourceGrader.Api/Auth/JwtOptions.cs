using System.ComponentModel.DataAnnotations;

namespace SourceGrader.Api.Auth;

/// <summary>
/// Stores options for JWTs.
/// </summary>
public class JwtOptions
{
    /// <summary>
    /// Configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "Jwt";

    /// <summary>
    /// HMAC signing secret (at least 32 characters).
    /// </summary>
    [Required, MinLength(32)]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Issuer written to and required on tokens.
    /// </summary>
    [Required]
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Audience written to and required on tokens.
    /// </summary>
    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// How long a token stays valid.
    /// </summary>
    [Range(1, 10080)]
    public int ExpiryMinutes { get; set; } = 60;
}
