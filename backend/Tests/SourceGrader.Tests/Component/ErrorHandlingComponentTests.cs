using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;
using SourceGrader.Tests.Integration;

namespace SourceGrader.Tests.Component;

/// <summary>
/// ServiceExceptionHandler + IProblemDetailsService + controllers + services, using the real exception pipeline.
/// </summary>
public class ErrorHandlingComponentTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    /// <summary>
    /// Asserts the response is a ProblemDetails with the given status, title and detail.
    /// </summary>
    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string title, string detail)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadProblemAsync(response);
        Assert.Equal((int)status, problem.Status);
        Assert.Equal(title, problem.Title);
        Assert.Equal(detail, problem.Detail);
    }

    [Fact]
    public async Task CT03_EachServiceExceptionBecomesTheRightProblemDetailsResponse()
    {
        var anonymous = CreateAnonymousClient();
        var owner = await SignUpAsync(UserRole.Instructor, "taken");
        var other = await SignUpAsync(UserRole.Instructor);
        var course = await CreateCourseAsync(owner);

        var shortPassword = await anonymous.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "A", lastName = "B", username = "newuser", emailAddress = "new@example.com", password = "short", role = UserRole.Student,
        }, Json);
        await AssertProblemAsync(shortPassword, HttpStatusCode.BadRequest, "Invalid request", "Password must be at least 8 characters.");

        var wrongPassword = await anonymous.PostAsJsonAsync("/api/auth/login", new { username = "taken", password = "WrongPass123" }, Json);
        await AssertProblemAsync(wrongPassword, HttpStatusCode.Unauthorized, "Unauthorized", "Invalid username/email or password.");

        var forbidden = await other.Client.GetAsync($"/api/courses/{course.Id}");
        await AssertProblemAsync(forbidden, HttpStatusCode.Forbidden, "Forbidden", "You do not have access to this course.");

        var notFound = await owner.Client.GetAsync("/api/assignments/9999");
        await AssertProblemAsync(notFound, HttpStatusCode.NotFound, "Not found", "Assignment 9999 was not found.");

        var conflict = await anonymous.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "A", lastName = "B", username = "taken", emailAddress = "different@example.com", password = Password, role = UserRole.Student,
        }, Json);
        await AssertProblemAsync(conflict, HttpStatusCode.Conflict, "Conflict", "That username is already taken.");

        var malformed = await anonymous.PostAsync("/api/auth/register", new StringContent("{ not json", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        var body = await malformed.Content.ReadAsStringAsync();
        Assert.DoesNotContain("   at ", body);
    }
}
