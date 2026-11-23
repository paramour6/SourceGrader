using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Auth;

/// <summary>
/// A signed access token (Token) and the UTC time it expires (ExpiresAtUtc).
/// </summary>
public record AccessToken(string Token, DateTime ExpiresAtUtc);

/// <summary>
/// Issues JWT access tokens for users.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Creates a signed JWT carrying user information and claims.
    /// </summary>
    AccessToken CreateToken(User user);
}
