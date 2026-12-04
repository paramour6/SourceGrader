using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Auth;

/// <summary>
/// Creates HMAC-SHA256 signed JWTs from the configured JWT options.
/// </summary>
public class JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : IJwtTokenService
{
    /// <summary>
    /// Claim type holding the user's role; configured as the role claim type on validation.
    /// </summary>
    public const string RoleClaim = "role";

    private readonly JsonWebTokenHandler _handler = new();

    /// <summary>
    /// Creates a signed JWT carrying the user's id, username, email, and role claims.
    /// </summary>
    public AccessToken CreateToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var jwt = options.Value;
        var expires = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(jwt.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
                new Claim(JwtRegisteredClaimNames.Email, user.EmailAddress),
                new Claim(RoleClaim, user.Role.ToString()),
            ]),
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                SecurityAlgorithms.HmacSha256),
        };

        return new AccessToken(_handler.CreateToken(descriptor), expires);
    }
}
