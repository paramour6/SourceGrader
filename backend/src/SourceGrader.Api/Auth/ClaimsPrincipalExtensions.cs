using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using SourceGrader.Api.Services.Exceptions;

namespace SourceGrader.Api.Auth;

/// <summary>
/// Extension methods for reading user information from a claims principal.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Gets the authenticated user ID from the JWT "sub" claim.
    /// </summary>
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedException("The token does not identify a user.");
    }
}
