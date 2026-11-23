using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;
using SourceGrader.Tests.Integration;

namespace SourceGrader.Tests.Component;

/// <summary>
/// User management subsystem: UserController + UserService + UserRepository + UnitOfWork + BCryptPasswordHasher + database.
/// </summary>
public class UserManagementComponentTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task CT04_ProfilePasswordAndDeletion_PersistThroughAllLayers()
    {
        var student = await SignUpAsync(UserRole.Student, "grace");
        await SignUpAsync(UserRole.Student, "userb");
        var instructor = await SignUpAsync(UserRole.Instructor);
        var course = await CreateCourseAsync(instructor);
        await JoinCourseAsync(student, course.Code!);

        var update = await student.Client.PutAsJsonAsync("/api/users/me", new
        {
            firstName = " Grace ", lastName = "Hopper", username = "grace", emailAddress = "GRACE@Example.com",
            department = "Not for students", major = "CS",
        }, Json);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        await using (var db = NewContext())
        {
            var row = await db.Users.SingleAsync(u => u.Id == student.User.Id);
            Assert.Equal("Grace", row.FirstName);
            Assert.Equal("grace@example.com", row.EmailAddress);
            Assert.Equal(UserRole.Student, row.Role);
            Assert.Null(row.Department);
        }

        var taken = await student.Client.PutAsJsonAsync("/api/users/me", new
        {
            firstName = "Grace", lastName = "Hopper", username = "userb", emailAddress = "grace@example.com",
        }, Json);
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        await using (var db = NewContext())
        {
            Assert.Equal("grace", (await db.Users.SingleAsync(u => u.Id == student.User.Id)).Username);
        }

        string hashBefore;
        await using (var db = NewContext())
        {
            hashBefore = (await db.Users.SingleAsync(u => u.Id == student.User.Id)).PasswordHash;
        }

        var wrongCurrent = await student.Client.PutAsJsonAsync("/api/users/me/password", new { currentPassword = "Wrong12345", newPassword = "NewPassw0rd!" }, Json);
        var weakNew = await student.Client.PutAsJsonAsync("/api/users/me/password", new { currentPassword = Password, newPassword = "short" }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongCurrent.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, weakNew.StatusCode);
        await using (var db = NewContext())
        {
            Assert.Equal(hashBefore, (await db.Users.SingleAsync(u => u.Id == student.User.Id)).PasswordHash);
        }

        var change = await student.Client.PutAsJsonAsync("/api/users/me/password", new { currentPassword = Password, newPassword = "NewPassw0rd!" }, Json);
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        await using (var db = NewContext())
        {
            var hash = (await db.Users.SingleAsync(u => u.Id == student.User.Id)).PasswordHash;
            Assert.NotEqual(hashBefore, hash);
            Assert.True(BCrypt.Net.BCrypt.EnhancedVerify("NewPassw0rd!", hash));
            Assert.False(BCrypt.Net.BCrypt.EnhancedVerify(Password, hash));
        }

        Assert.Equal(HttpStatusCode.Conflict, (await instructor.Client.DeleteAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await student.Client.DeleteAsync("/api/users/me")).StatusCode);

        await using var verify = NewContext();
        Assert.False(await verify.Users.AnyAsync(u => u.Id == student.User.Id));
        Assert.Empty(await verify.StudentCourses.ToListAsync());
        Assert.True(await verify.Courses.AnyAsync(c => c.Id == course.Id));
        Assert.True(await verify.Users.AnyAsync(u => u.Id == instructor.User.Id));
    }

    [Fact]
    public async Task CT05_ConcurrentRegistrationsAndJoins_ResolveToOneSuccessAndOneConflict()
    {
        var client = CreateAnonymousClient();
        Task<HttpResponseMessage> Register(string email) => client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "Race", lastName = "Condition", username = "racer", emailAddress = email, password = Password, role = UserRole.Student,
        }, Json);

        var registrations = await Task.WhenAll(Register("one@example.com"), Register("two@example.com"));
        Assert.Equal(1, registrations.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, registrations.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var course = await CreateCourseAsync(instructor);
        Task<HttpResponseMessage> Join() => student.Client.PostAsJsonAsync("/api/courses/join", new { code = course.Code }, Json);

        var joins = await Task.WhenAll(Join(), Join());
        Assert.Equal(1, joins.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, joins.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        await using var db = NewContext();
        Assert.Equal(1, await db.Users.CountAsync(u => u.Username == "racer"));
        Assert.Equal(1, await db.StudentCourses.CountAsync());
    }
}
