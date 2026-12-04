using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Integration;

/// <summary>
/// Integration tests for the course endpoints.
/// </summary>
public class CourseIntegrationTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task InstructorCreatesCourse_StudentJoinsWithCode_AndBothSeeItWithCorrectCodeVisibility()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student, "joiner");

        var course = await CreateCourseAsync(instructor);
        Assert.Equal(6, course.Code!.Length);
        Assert.Equal("Test Instructor", course.InstructorName);

        // Codes are case-insensitive and tolerate surrounding whitespace.
        var join = await student.Client.PostAsJsonAsync("/api/courses/join", new { code = $" {course.Code.ToLowerInvariant()} " }, Json);
        Assert.Equal(HttpStatusCode.OK, join.StatusCode);
        Assert.Null((await ReadAsync<CourseDto>(join)).Code);

        var studentList = await ReadAsync<List<CourseDto>>(await student.Client.GetAsync("/api/courses"));
        var instructorList = await ReadAsync<List<CourseDto>>(await instructor.Client.GetAsync("/api/courses"));
        Assert.Equal(course.Id, Assert.Single(studentList).Id);
        Assert.Null(studentList[0].Code);
        Assert.Equal(course.Code, Assert.Single(instructorList).Code);

        var roster = await ReadAsync<List<UserDto>>(await instructor.Client.GetAsync($"/api/courses/{course.Id}/students"));
        Assert.Equal("joiner", Assert.Single(roster).Username);
        Assert.Equal(HttpStatusCode.OK, (await student.Client.GetAsync($"/api/courses/{course.Id}/students")).StatusCode);

        await using var db = NewContext();
        var enrollment = await db.StudentCourses.SingleAsync();
        Assert.Equal((course.Id, student.User.Id), (enrollment.CourseId, enrollment.StudentId));
    }

    [Fact]
    public async Task CourseAccess_IsLimitedToOwnerAndEnrolledStudents_AndJoinErrorsAreReported()
    {
        var owner = await SignUpAsync(UserRole.Instructor);
        var otherInstructor = await SignUpAsync(UserRole.Instructor);
        var enrolled = await SignUpAsync(UserRole.Student);
        var outsider = await SignUpAsync(UserRole.Student);
        var course = await CreateCourseAsync(owner);
        await JoinCourseAsync(enrolled, course.Code!);

        Assert.Equal(HttpStatusCode.OK, (await owner.Client.GetAsync($"/api/courses/{course.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await enrolled.Client.GetAsync($"/api/courses/{course.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.Client.GetAsync($"/api/courses/{course.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherInstructor.Client.GetAsync($"/api/courses/{course.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.GetAsync("/api/courses/9999")).StatusCode);

        var joinAgain = await enrolled.Client.PostAsJsonAsync("/api/courses/join", new { code = course.Code }, Json);
        var unknownCode = await outsider.Client.PostAsJsonAsync("/api/courses/join", new { code = "ZZZZZZ" }, Json);
        var blankCode = await outsider.Client.PostAsJsonAsync("/api/courses/join", new { code = "   " }, Json);
        Assert.Equal(HttpStatusCode.Conflict, joinAgain.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownCode.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blankCode.StatusCode);

        await using var db = NewContext();
        Assert.Equal(1, await db.StudentCourses.CountAsync());
    }

    [Fact]
    public async Task StudentLeavesCourse_LosesAccess_AndCanRejoinWithTheCode()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var course = await CreateCourseAsync(instructor);
        await JoinCourseAsync(student, course.Code!);

        Assert.Equal(HttpStatusCode.NoContent, (await student.Client.DeleteAsync($"/api/courses/{course.Id}/enrollment")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await student.Client.DeleteAsync($"/api/courses/{course.Id}/enrollment")).StatusCode);

        Assert.Empty(await ReadAsync<List<CourseDto>>(await student.Client.GetAsync("/api/courses")));
        Assert.Equal(HttpStatusCode.Forbidden, (await student.Client.GetAsync($"/api/courses/{course.Id}")).StatusCode);
        Assert.Empty(await ReadAsync<List<UserDto>>(await instructor.Client.GetAsync($"/api/courses/{course.Id}/students")));

        await JoinCourseAsync(student, course.Code!);
        Assert.Equal(HttpStatusCode.OK, (await student.Client.GetAsync($"/api/courses/{course.Id}")).StatusCode);
    }
}
