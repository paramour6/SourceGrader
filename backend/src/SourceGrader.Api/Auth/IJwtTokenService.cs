using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Auth;

public record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    /// <summary>
    /// Creates a signed JWT carrying user information and claims.
    /// </summary>
    AccessToken CreateToken(User user);
}
