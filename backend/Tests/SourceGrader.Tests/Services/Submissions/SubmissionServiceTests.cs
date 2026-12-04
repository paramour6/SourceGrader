using Microsoft.Extensions.Logging;
using Moq;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Api.Services.Uploads;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Services.Submissions;

/// <summary>
/// Unit tests for SubmissionService using a mocked unit of work, in-memory storage, and a fixed clock.
/// </summary>
public class SubmissionServiceTests : ServiceTestBase
{
    private const int StudentId = 2;
    private const int CourseId = 10;
    private const int AssignmentId = 20;

    private static readonly DateTime Now = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryFileStorage _storage = new();
    private readonly SubmissionService _service;

    /// <summary>
    /// A time provider that always returns the same UTC time.
    /// </summary>
    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow);
    }

    /// <summary>
    /// Creates the service under test with the fixed clock.
    /// </summary>
    public SubmissionServiceTests()
    {
        _service = new SubmissionService(UnitOfWork.Object, _storage, new FixedTimeProvider(Now), new Mock<ILogger<SubmissionService>>().Object);
    }

    private static SubmissionUpload[] OneFile(string path = "main.py", string content = "print('hi')")
        => [new SubmissionUpload(path, System.Text.Encoding.UTF8.GetBytes(content))];

    /// <summary>
    /// Makes the repositories return an assignment ending at endDate and the student's enrollment state.
    /// </summary>
    private void SetupAssignment(DateTime endDate, bool enrolled = true)
    {
        var assignment = Make.Assignment(CourseId, endDate);
        assignment.Id = AssignmentId;
        Assignments.Setup(r => r.GetByIdAsync(AssignmentId, Ct)).ReturnsAsync(assignment);
        Courses.Setup(r => r.IsEnrolledAsync(CourseId, StudentId, Ct)).ReturnsAsync(enrolled);
    }

    [Fact]
    public async Task SubmitAsync_CreatesSubmissionAndStoresFiles()
    {
        SetupAssignment(Now.AddDays(1));

        var result = await _service.SubmitAsync(StudentId, AssignmentId, OneFile(), "  notes ");

        Assert.Equal(Now, result.Date);
        Assert.Equal("notes", result.Notes);
        var file = Assert.Single(result.Files);
        Assert.Equal("main.py", file.Path);
        Assert.Equal(11, file.SizeBytes);
        Assert.StartsWith($"{AssignmentId}/{StudentId}/", file.BlobName);
        Assert.Equal("print('hi')", await _storage.ReadTextAsync(file.BlobName));
        Submissions.Verify(r => r.Add(result), Times.Once);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task SubmitAsync_Resubmitting_ReplacesFilesAndFeedbackAndDeletesOldBlobs()
    {
        SetupAssignment(Now.AddDays(1));
        var oldFile = new SubmissionFile { Id = 1, Path = "old.py", BlobName = "old/old.py", SizeBytes = 3 };
        var existing = new Submission { Id = 5, StudentId = StudentId, AssignmentId = AssignmentId, Date = Now.AddDays(-1), Notes = "old", Files = [oldFile] };
        Submissions.Setup(r => r.GetByStudentAndAssignmentAsync(StudentId, AssignmentId, Ct)).ReturnsAsync(existing);
        await _storage.UploadAsync("old/old.py", [1, 2, 3]);

        var result = await _service.SubmitAsync(StudentId, AssignmentId, OneFile("new.py"), null);

        Assert.Same(existing, result);
        Assert.Null(result.Notes);
        Assert.Equal(["new.py"], result.Files.Select(f => f.Path));
        Submissions.Verify(r => r.Add(It.IsAny<Submission>()), Times.Never);
        Submissions.Verify(r => r.RemoveFiles(It.Is<IEnumerable<SubmissionFile>>(f => f.Single() == oldFile)), Times.Once);
        Feedbacks.Verify(r => r.RemoveBySubmissionIdAsync(5, Ct), Times.Once);
        Assert.DoesNotContain("old/old.py", _storage.BlobNames);
        Assert.Single(_storage.BlobNames);
    }

    [Fact]
    public async Task SubmitAsync_AlreadyGraded_Throws()
    {
        SetupAssignment(Now.AddDays(1));
        var graded = new Submission { StudentId = StudentId, AssignmentId = AssignmentId, GradedAssignment = new GradedAssignment() };
        Submissions.Setup(r => r.GetByStudentAndAssignmentAsync(StudentId, AssignmentId, Ct)).ReturnsAsync(graded);

        await Assert.ThrowsAsync<ConflictException>(() => _service.SubmitAsync(StudentId, AssignmentId, OneFile(), null));
        Assert.Empty(_storage.BlobNames);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task SubmitAsync_NoFiles_Throws()
    {
        SetupAssignment(Now.AddDays(1));

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.SubmitAsync(StudentId, AssignmentId, [], null));
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task SubmitAsync_SaveFails_RemovesUploadedBlobs()
    {
        SetupAssignment(Now.AddDays(1));
        SetupSaveThrowsUniqueViolation();

        await Assert.ThrowsAsync<ConflictException>(() => _service.SubmitAsync(StudentId, AssignmentId, OneFile(), null));
        Assert.Empty(_storage.BlobNames);
    }

    [Fact]
    public async Task SubmitAsync_AfterEndDate_Throws()
    {
        SetupAssignment(Now.AddMinutes(-1));

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.SubmitAsync(StudentId, AssignmentId, OneFile(), null));
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task SubmitAsync_NotEnrolled_Throws()
    {
        SetupAssignment(Now.AddDays(1), enrolled: false);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.SubmitAsync(StudentId, AssignmentId, OneFile(), null));
    }

    [Fact]
    public async Task SubmitAsync_UnknownAssignment_Throws()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.SubmitAsync(StudentId, AssignmentId, OneFile(), null));
    }

    [Fact]
    public async Task GetRosterAsync_ListsEveryEnrolledStudentWithTheirSubmission()
    {
        var assignment = Make.Assignment(CourseId);
        assignment.Id = AssignmentId;
        Assignments.Setup(r => r.GetByIdAsync(AssignmentId, Ct)).ReturnsAsync(assignment);
        var course = Make.Course(instructorId: 1);
        course.Id = CourseId;
        Courses.Setup(r => r.GetByIdAsync(CourseId, Ct)).ReturnsAsync(course);
        var submitted = Make.User(); submitted.Id = 2;
        var missing = Make.User(); missing.Id = 3;
        Courses.Setup(r => r.GetStudentsAsync(CourseId, Ct)).ReturnsAsync([submitted, missing]);
        var submission = new Submission { Id = 9, StudentId = 2, AssignmentId = AssignmentId };
        Submissions.Setup(r => r.GetByAssignmentIdAsync(AssignmentId, Ct)).ReturnsAsync([submission]);

        var roster = await _service.GetRosterAsync(1, AssignmentId);

        Assert.Same(submission, roster[0].Submission);
        Assert.Null(roster[1].Submission);
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetRosterAsync(99, AssignmentId));
    }

    [Fact]
    public async Task GetDetailAsync_AllowsOnlyTheStudentAndTheInstructor()
    {
        var course = Make.Course(instructorId: 1);
        var assignment = Make.Assignment(CourseId);
        assignment.Course = course;
        Submissions.Setup(r => r.GetWithDetailsAsync(9, Ct)).ReturnsAsync(new Submission { Id = 9, StudentId = StudentId, Assignment = assignment });

        Assert.Equal(9, (await _service.GetDetailAsync(StudentId, 9)).Id);
        Assert.Equal(9, (await _service.GetDetailAsync(1, 9)).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetDetailAsync(77, 9));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetDetailAsync(1, 10));
    }
}
