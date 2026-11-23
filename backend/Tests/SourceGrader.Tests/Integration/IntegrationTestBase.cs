using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Data;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Integration;

/// <summary>
/// Hosts the real API (routing, JWT auth, validation, services, repositories) in-process against the
/// throwaway test database, and gives each test a clean database.
/// </summary>
[Collection(DatabaseCollection.Name)]
public abstract class IntegrationTestBase(DatabaseFixture fixture) : IAsyncLifetime
{
    protected const string Password = "Passw0rd!123";

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private WebApplicationFactory<Program> _factory = null!;
    private int _actorCounter;

    /// <summary>A signed-in user: an HTTP client carrying the user's bearer token.</summary>
    protected sealed record Actor(HttpClient Client, UserDto User, string Token);

    protected SourceGraderDbContext NewContext() => fixture.CreateContext();

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = fixture.ConnectionString })));
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    protected HttpClient CreateAnonymousClient()
        => _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>Registers and logs in a new user through the API.</summary>
    protected async Task<Actor> SignUpAsync(UserRole role, string? username = null, string? firstName = null, string? lastName = null)
    {
        var n = Interlocked.Increment(ref _actorCounter);
        username ??= $"{role.ToString().ToLowerInvariant()}{n}";

        var register = await CreateAnonymousClient().PostAsJsonAsync("/api/auth/register", new
        {
            firstName = firstName ?? "Test",
            lastName = lastName ?? role.ToString(),
            username,
            emailAddress = $"{username}@example.com",
            password = Password,
            role,
            department = role == UserRole.Instructor ? "Computer Science" : null,
            major = role == UserRole.Student ? "Software Engineering" : null,
        }, Json);
        Assert.Equal(System.Net.HttpStatusCode.Created, register.StatusCode);

        return await LoginAsync(username, Password);
    }

    protected async Task<Actor> LoginAsync(string usernameOrEmail, string password)
    {
        var client = CreateAnonymousClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username = usernameOrEmail, password }, Json);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        var login = (await response.Content.ReadFromJsonAsync<LoginResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return new Actor(client, login.User, login.Token);
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static async Task<ProblemDetails> ReadProblemAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<ProblemDetails>(Json))!;

    protected async Task<CourseDto> CreateCourseAsync(Actor instructor, string name = "CST-451 Capstone")
    {
        var response = await instructor.Client.PostAsJsonAsync("/api/courses", new { name, description = "Capstone course", department = "CS" }, Json);
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        return await ReadAsync<CourseDto>(response);
    }

    protected async Task JoinCourseAsync(Actor student, string code)
    {
        var response = await student.Client.PostAsJsonAsync("/api/courses/join", new { code }, Json);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }

    protected async Task<AssignmentDto> CreateAssignmentAsync(Actor instructor, int courseId, string name = "Project 1")
    {
        var response = await instructor.Client.PostAsJsonAsync($"/api/courses/{courseId}/assignments", new
        {
            name,
            description = "Build it",
            startDate = DateTime.UtcNow.AddDays(-1),
            endDate = DateTime.UtcNow.AddDays(14),
        }, Json);
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        return await ReadAsync<AssignmentDto>(response);
    }
}
