using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Integration;

/// <summary>
/// Integration tests for the assignment endpoints.
/// </summary>
public class AssignmentIntegrationTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task InstructorCreatesAssignment_EnrolledStudentsSeeItInCreationOrder_OutsidersAreForbidden()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var outsider = await SignUpAsync(UserRole.Student);
        var course = await CreateCourseAsync(instructor);
        await JoinCourseAsync(student, course.Code!);

        // The later due date is created first, so creation order differs from due-date order.
        var first = await CreateAssignmentAsync(instructor, course.Id, "Second due");
        var second = await instructor.Client.PostAsJsonAsync($"/api/courses/{course.Id}/assignments", new
        {
            name = "  First due  ", startDate = DateTime.UtcNow, endDate = DateTime.UtcNow.AddDays(1),
        }, Json);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.NotNull(second.Headers.Location);
        var secondDto = await ReadAsync<AssignmentDto>(second);
        Assert.Equal("First due", secondDto.Name);

        var list = await ReadAsync<List<AssignmentDto>>(await student.Client.GetAsync($"/api/courses/{course.Id}/assignments"));
        Assert.Equal([first.Id, secondDto.Id], list.Select(a => a.Id));

        var single = await student.Client.GetAsync($"/api/assignments/{first.Id}");
        Assert.Equal(HttpStatusCode.OK, single.StatusCode);
        Assert.Equal(course.Id, (await ReadAsync<AssignmentDto>(single)).CourseId);

        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.Client.GetAsync($"/api/courses/{course.Id}/assignments")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.Client.GetAsync($"/api/assignments/{first.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await student.Client.GetAsync("/api/assignments/9999")).StatusCode);

        await using var db = NewContext();
        Assert.All(await db.Assignments.ToListAsync(), a => Assert.Equal(DateTimeKind.Utc, a.EndDate.Kind));
    }

    [Fact]
    public async Task CreateAssignment_EnforcesRoleOwnershipAndDateRules()
    {
        var owner = await SignUpAsync(UserRole.Instructor);
        var otherInstructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var course = await CreateCourseAsync(owner);
        await JoinCourseAsync(student, course.Code!);
        var url = $"/api/courses/{course.Id}/assignments";
        var start = DateTime.UtcNow;

        var studentAttempt = await student.Client.PostAsJsonAsync(url, new { name = "X", startDate = start, endDate = start.AddDays(1) }, Json);
        var otherInstructorAttempt = await otherInstructor.Client.PostAsJsonAsync(url, new { name = "X", startDate = start, endDate = start.AddDays(1) }, Json);
        var unknownCourse = await owner.Client.PostAsJsonAsync("/api/courses/9999/assignments", new { name = "X", startDate = start, endDate = start.AddDays(1) }, Json);
        var endBeforeStart = await owner.Client.PostAsJsonAsync(url, new { name = "X", startDate = start, endDate = start.AddDays(-1) }, Json);
        var blankName = await owner.Client.PostAsJsonAsync(url, new { name = "  ", startDate = start, endDate = start.AddDays(1) }, Json);
        var missingDates = await owner.Client.PostAsJsonAsync(url, new { name = "X" }, Json);

        Assert.Equal(HttpStatusCode.Forbidden, studentAttempt.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, otherInstructorAttempt.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownCourse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, endBeforeStart.StatusCode);
        Assert.Equal("The end date must be after the start date.", (await ReadProblemAsync(endBeforeStart)).Detail);
        Assert.Equal(HttpStatusCode.BadRequest, blankName.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missingDates.StatusCode);

        await using var db = NewContext();
        Assert.Empty(await db.Assignments.ToListAsync());
    }

    [Fact]
    public async Task DeleteCourse_IsBlockedByAssignments_UntilTheyAreDeleted_ThenCascadesEnrollments()
    {
        var owner = await SignUpAsync(UserRole.Instructor);
        var otherInstructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var course = await CreateCourseAsync(owner);
        await JoinCourseAsync(student, course.Code!);
        var assignment = await CreateAssignmentAsync(owner, course.Id);

        Assert.Equal(HttpStatusCode.Forbidden, (await otherInstructor.Client.DeleteAsync($"/api/courses/{course.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.Client.DeleteAsync($"/api/courses/{course.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherInstructor.Client.DeleteAsync($"/api/assignments/{assignment.Id}")).StatusCode);

        var blocked = await owner.Client.DeleteAsync($"/api/courses/{course.Id}");
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.DeleteAsync($"/api/assignments/{assignment.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.DeleteAsync($"/api/courses/{course.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.DeleteAsync($"/api/courses/{course.Id}")).StatusCode);

        await using var db = NewContext();
        Assert.Empty(await db.Courses.ToListAsync());
        Assert.Empty(await db.Assignments.ToListAsync());
        Assert.Empty(await db.StudentCourses.ToListAsync());
        Assert.Equal(1, await db.Users.CountAsync(u => u.Id == student.User.Id));
    }

    [Fact]
    public async Task SubmissionsProtectTheirAssignmentAndStudent_FromDeletion()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var course = await CreateCourseAsync(instructor);
        await JoinCourseAsync(student, course.Code!);
        var assignment = await CreateAssignmentAsync(instructor, course.Id);

        // There is no submission endpoint yet, so the submission is seeded directly.
        await using (var db = NewContext())
        {
            await Seed.SubmissionAsync(
                db,
                await db.Users.SingleAsync(u => u.Id == student.User.Id),
                await db.Assignments.SingleAsync(a => a.Id == assignment.Id));
        }

        var deleteAssignment = await instructor.Client.DeleteAsync($"/api/assignments/{assignment.Id}");
        var deleteStudent = await student.Client.DeleteAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.Conflict, deleteAssignment.StatusCode);
        Assert.Equal("An assignment with submissions cannot be deleted.", (await ReadProblemAsync(deleteAssignment)).Detail);
        Assert.Equal(HttpStatusCode.Conflict, deleteStudent.StatusCode);
        Assert.Equal("A student with submissions cannot be deleted.", (await ReadProblemAsync(deleteStudent)).Detail);

        await using var verify = NewContext();
        Assert.Equal(1, await verify.Assignments.CountAsync());
        Assert.Equal(1, await verify.Submissions.CountAsync());
        Assert.Equal(1, await verify.Users.CountAsync(u => u.Id == student.User.Id));
        Assert.Equal(1, await verify.StudentCourses.CountAsync());
    }
}
