using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Integration;

/// <summary>
/// Integration tests for the account endpoints.
/// </summary>
public class AccountIntegrationTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Register_Login_AndReadProfile_FlowsThroughApiServiceAndDatabase()
    {
        var instructor = await SignUpAsync(UserRole.Instructor, "profLovelace");

        var me = await instructor.Client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var dto = await ReadAsync<UserDto>(me);
        Assert.Equal(instructor.User.Id, dto.Id);
        Assert.Equal("profLovelace", dto.Username);
        Assert.Equal("proflovelace@example.com", dto.EmailAddress);
        Assert.Equal(UserRole.Instructor, dto.Role);
        Assert.Equal("Computer Science", dto.Department);
        Assert.Null(dto.Major);

        await using var db = NewContext();
        var stored = await db.Users.SingleAsync();
        Assert.NotEqual(Password, stored.PasswordHash);
        Assert.StartsWith("$2", stored.PasswordHash);
        Assert.Equal(UserRole.Instructor, stored.Role);
    }

    [Fact]
    public async Task Login_AcceptsUsernameOrEmail_AndHidesWhichPartWasWrong()
    {
        await SignUpAsync(UserRole.Student, "ada");

        var byEmail = await LoginAsync("ADA@example.com", Password);
        Assert.Equal("ada", byEmail.User.Username);

        var client = CreateAnonymousClient();
        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new { username = "ada", password = "WrongPass123" }, Json);
        var unknownUser = await client.PostAsJsonAsync("/api/auth/login", new { username = "ghost", password = Password }, Json);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);
        var wrongPasswordProblem = await ReadProblemAsync(wrongPassword);
        var unknownUserProblem = await ReadProblemAsync(unknownUser);
        Assert.Equal("Invalid username/email or password.", wrongPasswordProblem.Detail);
        Assert.Equal(wrongPasswordProblem.Detail, unknownUserProblem.Detail);
    }

    [Fact]
    public async Task Register_RejectsDuplicateUsernameAndEmail_WithoutCreatingExtraRows()
    {
        await SignUpAsync(UserRole.Student, "grace");
        var client = CreateAnonymousClient();

        object Request(string username, string email) => new
        {
            firstName = "Other", lastName = "Person", username, emailAddress = email, password = Password, role = UserRole.Student,
        };

        var sameUsername = await client.PostAsJsonAsync("/api/auth/register", Request("grace", "other@example.com"), Json);
        var sameEmail = await client.PostAsJsonAsync("/api/auth/register", Request("other", "GRACE@Example.com"), Json);

        Assert.Equal(HttpStatusCode.Conflict, sameUsername.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, sameEmail.StatusCode);
        Assert.Equal("That username is already taken.", (await ReadProblemAsync(sameUsername)).Detail);
        Assert.Equal("An account with that email address already exists.", (await ReadProblemAsync(sameEmail)).Detail);

        await using var db = NewContext();
        Assert.Equal(1, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Register_InvalidRequests_ReturnBadRequestAndPersistNothing()
    {
        var client = CreateAnonymousClient();

        var missingFields = await client.PostAsJsonAsync("/api/auth/register", new { username = "x" }, Json);
        var unknownRole = await client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "A", lastName = "B", username = "abc", emailAddress = "abc@example.com", password = Password, role = "Admin",
        }, Json);
        var shortPassword = await client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "A", lastName = "B", username = "abc", emailAddress = "abc@example.com", password = "short", role = UserRole.Student,
        }, Json);
        var badUsername = await client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "A", lastName = "B", username = "has space", emailAddress = "abc@example.com", password = Password, role = UserRole.Student,
        }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, missingFields.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownRole.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badUsername.StatusCode);

        await using var db = NewContext();
        Assert.Empty(await db.Users.ToListAsync());
    }

    [Fact]
    public async Task ProtectedEndpoints_RejectMissingForgedAndExpiredTokens_AndEnforceRolePolicies()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);

        // Authentication: no token, garbage token, wrong signing key, correctly signed but expired.
        var anonymous = CreateAnonymousClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/courses")).StatusCode);

        string TokenFor(string key, DateTime expires) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new System.Security.Claims.ClaimsIdentity(
            [
                new System.Security.Claims.Claim("sub", instructor.User.Id.ToString()),
                new System.Security.Claims.Claim("role", "Instructor"),
            ]),
            Issuer = "SourceGrader.Api",
            Audience = "SourceGrader.Client",
            NotBefore = expires.AddHours(-2),
            Expires = expires,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        });

        var realKey = Environment.GetEnvironmentVariable("Jwt__Key")!;
        foreach (var token in new[]
        {
            "not.a.jwt",
            TokenFor("a-completely-different-secret-key-0123456789", DateTime.UtcNow.AddHours(1)),
            TokenFor(realKey, DateTime.UtcNow.AddMinutes(-30)),
        })
        {
            var client = CreateAnonymousClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/courses")).StatusCode);
        }

        // Authorization: role policies on instructor-only and student-only endpoints.
        var studentCreatesCourse = await student.Client.PostAsJsonAsync("/api/courses", new { name = "Nope" }, Json);
        var instructorJoins = await instructor.Client.PostAsJsonAsync("/api/courses/join", new { code = "ABC234" }, Json);
        Assert.Equal(HttpStatusCode.Forbidden, studentCreatesCourse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, instructorJoins.StatusCode);

        await using var db = NewContext();
        Assert.Empty(await db.Courses.ToListAsync());
    }

    [Fact]
    public async Task UpdateProfile_ChangesLoginIdentity_AndRejectsTakenUsername()
    {
        var student = await SignUpAsync(UserRole.Student, "before");
        await SignUpAsync(UserRole.Student, "taken");

        var conflict = await student.Client.PutAsJsonAsync("/api/users/me", new
        {
            firstName = "Test", lastName = "Student", username = "taken", emailAddress = "before@example.com", major = "Math",
        }, Json);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        var update = await student.Client.PutAsJsonAsync("/api/users/me", new
        {
            firstName = " Updated ", lastName = "Student", username = "after", emailAddress = "After@Example.com",
            department = "Ignored for students", major = "Mathematics",
        }, Json);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var dto = await ReadAsync<UserDto>(update);
        Assert.Equal("Updated", dto.FirstName);
        Assert.Equal("after@example.com", dto.EmailAddress);
        Assert.Equal(UserRole.Student, dto.Role);
        Assert.Equal("Mathematics", dto.Major);
        Assert.Null(dto.Department);

        var oldLogin = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/login", new { username = "before", password = Password }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        var newLogin = await LoginAsync("after", Password);
        Assert.Equal(student.User.Id, newLogin.User.Id);
    }

    [Fact]
    public async Task ChangePassword_ReplacesCredentials_AndValidatesCurrentAndNewPassword()
    {
        var student = await SignUpAsync(UserRole.Student, "pwuser");

        var wrongCurrent = await student.Client.PutAsJsonAsync("/api/users/me/password", new { currentPassword = "Wrong12345", newPassword = "NewPassw0rd!" }, Json);
        var tooShort = await student.Client.PutAsJsonAsync("/api/users/me/password", new { currentPassword = Password, newPassword = "short" }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongCurrent.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode);

        var change = await student.Client.PutAsJsonAsync("/api/users/me/password", new { currentPassword = Password, newPassword = "NewPassw0rd!" }, Json);
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

        var oldLogin = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/login", new { username = "pwuser", password = Password }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        await LoginAsync("pwuser", "NewPassw0rd!");
    }

    [Fact]
    public async Task DeleteAccount_RemovesUserAndEnrollments_ButIsBlockedForInstructorsWithCourses()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student, "leaving");
        var course = await CreateCourseAsync(instructor);
        await JoinCourseAsync(student, course.Code!);

        var blocked = await instructor.Client.DeleteAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);

        var deleted = await student.Client.DeleteAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        // The token is still cryptographically valid, but the account no longer exists.
        Assert.Equal(HttpStatusCode.NotFound, (await student.Client.GetAsync("/api/users/me")).StatusCode);
        var login = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/login", new { username = "leaving", password = Password }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        await using var db = NewContext();
        Assert.Empty(await db.StudentCourses.ToListAsync());
        Assert.Equal(1, await db.Courses.CountAsync());
    }
}
