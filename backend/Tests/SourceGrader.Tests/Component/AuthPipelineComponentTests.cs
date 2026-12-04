using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;
using SourceGrader.Tests.Integration;

namespace SourceGrader.Tests.Component;

/// <summary>
/// Auth subsystem: AuthController + UserService + BCryptPasswordHasher + JwtTokenService + JwtBearer middleware
/// + UserController + repositories + the test database, with no layer mocked.
/// </summary>
public class AuthPipelineComponentTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    private const string Issuer = "SourceGrader.Api";
    private const string Audience = "SourceGrader.Client";

    /// <summary>
    /// Creates a signed JWT with the given claims, key, audience and expiry.
    /// </summary>
    private static string Mint(string sub, string role, string? key = null, string audience = Audience, DateTime? expires = null)
    {
        var expiry = expires ?? DateTime.UtcNow.AddHours(1);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([new Claim("sub", sub), new Claim("role", role)]),
            Issuer = Issuer,
            Audience = audience,
            NotBefore = expiry.AddHours(-2),
            Expires = expiry,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key ?? Environment.GetEnvironmentVariable("Jwt__Key")!)),
                SecurityAlgorithms.HmacSha256),
        });
    }

    /// <summary>
    /// Creates an HTTP client sending the given bearer token.
    /// </summary>
    private HttpClient ClientWith(string token)
    {
        var client = CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task CT01_RegisterLoginTokenAndAuthenticatedRequest_WorkAsOnePipeline()
    {
        var register = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "Ada", lastName = "Lovelace", username = "ada", emailAddress = "ada@example.com",
            password = Password, role = UserRole.Student, major = "Math",
        }, Json);
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        await using (var db = NewContext())
        {
            var stored = await db.Users.SingleAsync();
            Assert.Contains("$12$", stored.PasswordHash);
            Assert.DoesNotContain(Password, stored.PasswordHash);
        }

        var loginResponse = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/login", new { username = "ada", password = Password }, Json);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await ReadAsync<LoginResponse>(loginResponse);
        Assert.InRange((login.ExpiresAtUtc - DateTime.UtcNow).TotalMinutes, 58, 61);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(login.Token);
        Assert.Equal(login.User.Id.ToString(), jwt.GetClaim("sub").Value);
        Assert.Equal("ada", jwt.GetClaim("unique_name").Value);
        Assert.Equal("ada@example.com", jwt.GetClaim("email").Value);
        Assert.Equal("Student", jwt.GetClaim("role").Value);
        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Contains(Audience, jwt.Audiences);

        var me = await ClientWith(login.Token).GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var body = await me.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(login.User.Id, (await ReadAsync<UserDto>(me)).Id);
    }

    [Fact]
    public async Task CT02_JwtMiddlewareAndPolicies_RejectBadTokensAndWrongRolesBeforeControllersRun()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var id = instructor.User.Id.ToString();

        Assert.Equal(HttpStatusCode.Unauthorized, (await CreateAnonymousClient().GetAsync("/api/courses")).StatusCode);

        foreach (var token in new[]
        {
            "not.a.jwt",
            Mint(id, "Instructor", key: "a-completely-different-secret-key-0123456789"),
            Mint(id, "Instructor", audience: "SomeoneElse"),
            Mint(id, "Instructor", expires: DateTime.UtcNow.AddMinutes(-30)),
        })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWith(token).GetAsync("/api/courses")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await student.Client.PostAsJsonAsync("/api/courses", new { name = "Nope" }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await instructor.Client.PostAsJsonAsync("/api/courses/join", new { code = "ABC234" }, Json)).StatusCode);

        await using (var db = NewContext())
        {
            Assert.Empty(await db.Courses.ToListAsync());
            Assert.Empty(await db.StudentCourses.ToListAsync());
        }

        // A validly signed token whose sub isn't numeric authenticates but cannot identify a user.
        Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWith(Mint("abc", "Student")).GetAsync("/api/users/me")).StatusCode);

        var created = await instructor.Client.PostAsJsonAsync("/api/courses", new { name = "Allowed" }, Json);
        var course = await ReadAsync<CourseDto>(created);
        var join = await student.Client.PostAsJsonAsync("/api/courses/join", new { code = course.Code }, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, join.StatusCode);
    }

    [Fact]
    public async Task CT08_LoginUpgradesWeakPasswordHash_OnlyWhenPasswordIsCorrect()
    {
        int weakId, otherId;
        string weakHash, otherHash;
        await using (var db = NewContext())
        {
            var weak = Make.User(username: "weak");
            weak.PasswordHash = BCrypt.Net.BCrypt.EnhancedHashPassword(Password, 10);
            var other = Make.User(username: "weak2");
            other.PasswordHash = BCrypt.Net.BCrypt.EnhancedHashPassword(Password, 10);
            db.Users.AddRange(weak, other);
            await db.SaveChangesAsync();
            (weakId, weakHash, otherId, otherHash) = (weak.Id, weak.PasswordHash, other.Id, other.PasswordHash);
        }

        Assert.Contains("$10$", weakHash);

        var wrong = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/login", new { username = "weak2", password = "WrongPass123" }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);

        var login = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/login", new { username = "weak", password = Password }, Json);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        await using var verify = NewContext();
        var upgraded = (await verify.Users.FindAsync(weakId))!.PasswordHash;
        Assert.Contains("$12$", upgraded);
        Assert.NotEqual(weakHash, upgraded);
        Assert.True(BCrypt.Net.BCrypt.EnhancedVerify(Password, upgraded));
        Assert.Equal(otherHash, (await verify.Users.FindAsync(otherId))!.PasswordHash);
    }
}
