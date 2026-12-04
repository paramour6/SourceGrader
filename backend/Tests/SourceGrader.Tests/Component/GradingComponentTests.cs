using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;
using SourceGrader.Tests.Integration;

namespace SourceGrader.Tests.Component;

/// <summary>
/// The review workflow: controllers + services + repositories + storage + database from upload to grade.
/// </summary>
public class GradingComponentTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task CT09_RubricFeedbackAndGrade_FlowFromSubmittedToGradedForBothSides()
    {
        var instructor = await SignUpAsync(UserRole.Instructor);
        var student = await SignUpAsync(UserRole.Student);
        var assignment = await CreateAssignmentWithStudentsAsync(instructor, student);
        var rubricUrl = $"/api/assignments/{assignment.Id}/rubric";

        Assert.Equal(HttpStatusCode.NoContent, (await instructor.Client.GetAsync(rubricUrl)).StatusCode);
        var created = await instructor.Client.PostAsJsonAsync(rubricUrl, new
        {
            criteria = new[]
            {
                new { name = "Code Cleanliness", description = (string?)"Easy to read", pointsWorth = 5 },
                new { name = "Correctness", description = (string?)null, pointsWorth = 10 },
            },
        }, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var rubric = await ReadAsync<RubricDto>(created);
        Assert.Equal(15, rubric.PointsTotal);
        Assert.Equal(HttpStatusCode.Conflict, (await instructor.Client.PostAsJsonAsync(rubricUrl, new { criteria = new[] { new { name = "x", pointsWorth = 1 } } }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.Client.PostAsJsonAsync(rubricUrl, new { criteria = new[] { new { name = "x", pointsWorth = 1 } } }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await student.Client.GetAsync(rubricUrl)).StatusCode);

        var submission = await ReadAsync<SubmissionDto>(await SubmitFilesAsync(student, assignment.Id, ("main.py", "x = 1\ny = 2\n")));
        var detail = await ReadAsync<SubmissionDetailDto>(await instructor.Client.GetAsync($"/api/submissions/{submission.Id}"));
        var fileUrl = detail.Files.Single().FileUrl;
        var feedbackUrl = $"/api/submissions/{submission.Id}/feedback";

        var lineComment = await instructor.Client.PostAsJsonAsync(feedbackUrl, new { fileUrl, lineStart = 1, message = "Use a better name" }, Json);
        var charComment = await instructor.Client.PostAsJsonAsync(feedbackUrl, new { fileUrl, lineStart = 2, columnStart = 1, columnEnd = 1, message = "Why y?" }, Json);
        Assert.Equal(HttpStatusCode.OK, lineComment.StatusCode);
        Assert.Equal(HttpStatusCode.OK, charComment.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await instructor.Client.PostAsJsonAsync(feedbackUrl, new { fileUrl = "nope", lineStart = 1, message = "x" }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.Client.PostAsJsonAsync(feedbackUrl, new { fileUrl, lineStart = 1, message = "x" }, Json)).StatusCode);

        // Students only see feedback once the submission is graded.
        var before = await ReadAsync<SubmissionDetailDto>(await student.Client.GetAsync($"/api/submissions/{submission.Id}"));
        Assert.Equal(SubmissionStatus.Submitted, before.Status);
        Assert.Empty(before.Feedback);

        var gradeUrl = $"/api/submissions/{submission.Id}/grade";
        var criteria = rubric.Criteria;
        var tooHigh = await instructor.Client.PutAsJsonAsync(gradeUrl, new { scores = new[] { new { rubricCriteriaId = criteria[0].Id, pointsReceived = 6 }, new { rubricCriteriaId = criteria[1].Id, pointsReceived = 1 } } }, Json);
        var incomplete = await instructor.Client.PutAsJsonAsync(gradeUrl, new { scores = new[] { new { rubricCriteriaId = criteria[0].Id, pointsReceived = 1 } } }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, tooHigh.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);

        var graded = await instructor.Client.PutAsJsonAsync(gradeUrl, new { scores = new[] { new { rubricCriteriaId = criteria[0].Id, pointsReceived = 4, message = (string?)"Nice" }, new { rubricCriteriaId = criteria[1].Id, pointsReceived = 7, message = (string?)null } } }, Json);
        Assert.Equal(HttpStatusCode.NoContent, graded.StatusCode);

        var after = await ReadAsync<SubmissionDetailDto>(await student.Client.GetAsync($"/api/submissions/{submission.Id}"));
        Assert.Equal(SubmissionStatus.Graded, after.Status);
        Assert.Equal((11, 15), (after.Grade!.TotalPointsReceived, after.Grade.TotalPointsPossible));
        Assert.Equal(["Nice", null], after.Grade.Criteria.Select(c => c.Message));
        Assert.Equal(2, after.Feedback.Count);
        Assert.Equal((1, 1, null, null), (after.Feedback[0].LineStart, after.Feedback[0].LineEnd, after.Feedback[0].ColumnStart, after.Feedback[0].ColumnEnd));
        Assert.Equal((2, 1, 1), (after.Feedback[1].LineStart, after.Feedback[1].ColumnStart, after.Feedback[1].ColumnEnd));

        var myList = await ReadAsync<List<SubmissionDto>>(await student.Client.GetAsync($"/api/courses/{assignment.CourseId}/submissions/mine"));
        Assert.Equal((SubmissionStatus.Graded, 11), (myList.Single().Status, myList.Single().PointsReceived));
        var roster = await ReadAsync<List<SubmissionRosterEntryDto>>(await instructor.Client.GetAsync($"/api/assignments/{assignment.Id}/submissions"));
        Assert.Equal(SubmissionStatus.Graded, roster.Single().Status);

        // A graded submission is locked for the student, but the instructor can regrade it.
        Assert.Equal(HttpStatusCode.Conflict, (await SubmitFilesAsync(student, assignment.Id, ("main.py", "changed"))).StatusCode);
        var regrade = await instructor.Client.PutAsJsonAsync(gradeUrl, new { scores = new[] { new { rubricCriteriaId = criteria[0].Id, pointsReceived = 5 }, new { rubricCriteriaId = criteria[1].Id, pointsReceived = 10 } } }, Json);
        Assert.Equal(HttpStatusCode.NoContent, regrade.StatusCode);

        var feedbackId = after.Feedback[0].Id;
        Assert.Equal(HttpStatusCode.NoContent, (await instructor.Client.DeleteAsync($"/api/feedback/{feedbackId}")).StatusCode);

        await using var db = NewContext();
        var grade = await db.GradedAssignments.Include(g => g.GradedAssignmentCriterias).SingleAsync();
        Assert.Equal(15, grade.TotalPointsReceived);
        Assert.Equal(2, grade.GradedAssignmentCriterias.Count);
        Assert.Equal(2, await db.GradedCriterias.CountAsync());
        Assert.Equal(1, await db.Feedbacks.CountAsync());
        Assert.Equal(1, await db.SubmissionFeedbacks.CountAsync());
    }
}
