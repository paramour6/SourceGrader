using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SourceGrader.Api.Auth;
using SourceGrader.Core.Entities;

namespace SourceGrader.Tests.Auth;

public class JwtTokenServiceTests
{
    private static readonly JwtOptions Jwt = new()
    {
        Key = new string('k', 48),
        Issuer = "test-issuer",
        Audience = "test-audience",
        ExpiryMinutes = 30,
    };

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static User MakeUser() => new()
    {
        Id = 42,
        Username = "alice",
        EmailAddress = "alice@example.com",
        Role = UserRole.Instructor,
    };

    private static JwtTokenService MakeService()
        => new(Microsoft.Extensions.Options.Options.Create(Jwt), new FixedTimeProvider(Now));

    private static TokenValidationParameters Validation() => new()
    {
        ValidIssuer = Jwt.Issuer,
        ValidAudience = Jwt.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Jwt.Key)),
        RoleClaimType = JwtTokenService.RoleClaim,
    };

    [Fact]
    public async Task CreateToken_ContainsIdentityAndRoleClaims()
    {
        var result = MakeService().CreateToken(MakeUser());

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(result.Token, Validation());

        Assert.True(validation.IsValid);
        Assert.Equal("42", validation.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal("alice", validation.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.UniqueName)?.Value);
        Assert.Equal("alice@example.com", validation.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Email)?.Value);
        Assert.True(validation.ClaimsIdentity.HasClaim(JwtTokenService.RoleClaim, "Instructor"));
    }

    [Fact]
    public void CreateToken_ExpiresAfterConfiguredMinutes()
    {
        var result = MakeService().CreateToken(MakeUser());

        Assert.Equal(Now.UtcDateTime.AddMinutes(30), result.ExpiresAtUtc);
    }

    [Fact]
    public async Task CreateToken_TokenSignedWithDifferentKey_IsRejected()
    {
        var result = MakeService().CreateToken(MakeUser());
        var parameters = Validation();
        parameters.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(new string('x', 48)));

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(result.Token, parameters);

        Assert.False(validation.IsValid);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
