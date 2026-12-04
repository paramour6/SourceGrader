using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;
using SourceGrader.Tests.Integration;

namespace SourceGrader.Tests.Component;

/// <summary>
/// Course and assignment subsystems: controllers + services + repositories + Npgsql timestamptz + database.
/// </summary>
public class CourseAssignmentComponentTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task CT06_CourseCodeAccessEnrollmentAndOrdering_WorkAcrossLayers()
    {
        var owner = await SignUpAsync(UserRole.Instructor);
        var otherInstructor = await SignUpAsync(UserRole.Instructor);
        var outsider = await SignUpAsync(UserRole.Student);

        var zoology = await CreateCourseAsync(owner, "Zoology");
        await CreateCourseAsync(owner, "Algebra");
        Assert.Matches("^[A-HJ-NP-Z2-9]{6}$", zoology.Code!);

        await using (var db = NewContext())
        {
            var stored = await db.Courses.SingleAsync(c => c.Id == zoology.Id);
            Assert.Equal(zoology.Code, stored.Code);
            Assert.Equal(owner.User.Id, stored.InstructorId);
        }

        var zed = await SignUpAsync(UserRole.Student, firstName: "Zed", lastName: "Adams");
        var amyBrown = await SignUpAsync(UserRole.Student, firstName: "Amy", lastName: "Brown");
        var amyAdams = await SignUpAsync(UserRole.Student, firstName: "Amy", lastName: "Adams");

        var padded = await zed.Client.PostAsJsonAsync("/api/courses/join", new { code = $" {zoology.Code!.ToLowerInvariant()} " }, Json);
        Assert.Equal(HttpStatusCode.OK, padded.StatusCode);
        Assert.Null((await ReadAsync<CourseDto>(padded)).Code);
        await JoinCourseAsync(amyBrown, zoology.Code);
        await JoinCourseAsync(amyAdams, zoology.Code);

        Assert.Equal(HttpStatusCode.OK, (await owner.Client.GetAsync($"/api/courses/{zoology.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await zed.Client.GetAsync($"/api/courses/{zoology.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.Client.GetAsync($"/api/courses/{zoology.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherInstructor.Client.GetAsync($"/api/courses/{zoology.Id}")).StatusCode);

        var roster = await ReadAsync<List<UserDto>>(await owner.Client.GetAsync($"/api/courses/{zoology.Id}/students"));
        Assert.Equal(["Amy Adams", "Zed Adams", "Amy Brown"], roster.Select(s => $"{s.FirstName} {s.LastName}"));

        var courses = await ReadAsync<List<CourseDto>>(await owner.Client.GetAsync("/api/courses"));
        Assert.Equal(["Algebra", "Zoology"], courses.Select(c => c.Name));

        Assert.Equal(HttpStatusCode.NoContent, (await zed.Client.DeleteAsync($"/api/courses/{zoology.Id}/enrollment")).StatusCode);
        Assert.Empty(await ReadAsync<List<CourseDto>>(await zed.Client.GetAsync("/api/courses")));

        await using var verify = NewContext();
        Assert.False(await verify.StudentCourses.AnyAsync(sc => sc.StudentId == zed.User.Id));
        Assert.Equal(2, await verify.StudentCourses.CountAsync());
    }

    [Fact]
    public async Task CT07_AssignmentDatesValidationAccessAndDeleteProtection_WorkAcrossLayers()
    {
        var owner = await SignUpAsync(UserRole.Instructor);
        var otherInstructor = await SignUpAsync(UserRole.Instructor);
        var enrolled = await SignUpAsync(UserRole.Student);
        var outsider = await SignUpAsync(UserRole.Student);
        var course = await CreateCourseAsync(owner);
        await JoinCourseAsync(enrolled, course.Code!);
        var url = $"/api/courses/{course.Id}/assignments";

        var created = await owner.Client.PostAsJsonAsync(url, new
        {
            name = "Offset dates",
            startDate = "2026-03-01T08:00:00-07:00",
            endDate = "2026-03-15T08:00:00-07:00",
        }, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var dto = await ReadAsync<AssignmentDto>(created);
        var expectedStart = new DateTime(2026, 3, 1, 15, 0, 0, DateTimeKind.Utc);
        var expectedEnd = new DateTime(2026, 3, 15, 15, 0, 0, DateTimeKind.Utc);
        Assert.Equal(expectedStart, dto.StartDate.ToUniversalTime());
        Assert.Equal(expectedEnd, dto.EndDate.ToUniversalTime());

        await using (var db = NewContext())
        {
            var stored = await db.Assignments.SingleAsync(a => a.Id == dto.Id);
            Assert.Equal(expectedStart, stored.StartDate);
            Assert.Equal(expectedEnd, stored.EndDate);
            Assert.Equal(DateTimeKind.Utc, stored.EndDate.Kind);
        }

        var endBeforeStart = await owner.Client.PostAsJsonAsync(url, new { name = "Bad", startDate = "2026-03-15T00:00:00Z", endDate = "2026-03-01T00:00:00Z" }, Json);
        var blankName = await owner.Client.PostAsJsonAsync(url, new { name = " ", startDate = "2026-03-01T00:00:00Z", endDate = "2026-03-02T00:00:00Z" }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, endBeforeStart.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blankName.StatusCode);

        var otherAttempt = await otherInstructor.Client.PostAsJsonAsync(url, new { name = "Mine now", startDate = "2026-03-01T00:00:00Z", endDate = "2026-03-02T00:00:00Z" }, Json);
        Assert.Equal(HttpStatusCode.Forbidden, otherAttempt.StatusCode);

        var second = await CreateAssignmentAsync(owner, course.Id, "Second created");
        var list = await ReadAsync<List<AssignmentDto>>(await enrolled.Client.GetAsync(url));
        Assert.Equal([dto.Id, second.Id], list.Select(a => a.Id));
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.Client.GetAsync(url)).StatusCode);

        await using (var db = NewContext())
        {
            Assert.Equal(2, await db.Assignments.CountAsync());
            await Seed.SubmissionAsync(
                db,
                await db.Users.SingleAsync(u => u.Id == enrolled.User.Id),
                await db.Assignments.SingleAsync(a => a.Id == dto.Id));
        }

        Assert.Equal(HttpStatusCode.Conflict, (await owner.Client.DeleteAsync($"/api/assignments/{dto.Id}")).StatusCode);

        await using var verify = NewContext();
        Assert.True(await verify.Assignments.AnyAsync(a => a.Id == dto.Id));
        Assert.Equal(1, await verify.Submissions.CountAsync());
    }
}
