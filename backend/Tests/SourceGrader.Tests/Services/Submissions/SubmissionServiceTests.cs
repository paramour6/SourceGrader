using Microsoft.Extensions.Logging;
using Moq;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Services.Submissions;

/// <summary>Unit tests for SubmissionService using a mocked unit of work and a fixed clock.</summary>
public class SubmissionServiceTests : ServiceTestBase
{
    private const int StudentId = 2;
    private const int CourseId = 10;
    private const int AssignmentId = 20;

    private static readonly DateTime Now = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly SubmissionService _service;

    /// <summary>A time provider that always returns the same UTC time.</summary>
    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow);
    }

    /// <summary>Creates the service under test with the fixed clock.</summary>
    public SubmissionServiceTests()
    {
        _service = new SubmissionService(UnitOfWork.Object, new FixedTimeProvider(Now), new Mock<ILogger<SubmissionService>>().Object);
    }

    /// <summary>Makes the repositories return an assignment ending at endDate and the student's enrollment state.</summary>
    private void SetupAssignment(DateTime endDate, bool enrolled = true)
    {
        var assignment = Make.Assignment(CourseId, endDate);
        assignment.Id = AssignmentId;
        Assignments.Setup(r => r.GetByIdAsync(AssignmentId, Ct)).ReturnsAsync(assignment);
        Courses.Setup(r => r.IsEnrolledAsync(CourseId, StudentId, Ct)).ReturnsAsync(enrolled);
    }

    [Fact]
    public async Task SubmitAsync_CreatesSubmission()
    {
        SetupAssignment(Now.AddDays(1));

        var result = await _service.SubmitAsync(StudentId, AssignmentId, "", "  notes ");

        Assert.Equal(Now, result.Date);
        Assert.Equal("notes", result.Notes);
        Submissions.Verify(r => r.Add(result), Times.Once);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task SubmitAsync_Resubmitting_OverwritesExisting()
    {
        SetupAssignment(Now.AddDays(1));
        var existing = new Submission { StudentId = StudentId, AssignmentId = AssignmentId, Date = Now.AddDays(-1), Notes = "old" };
        Submissions.Setup(r => r.GetByStudentAndAssignmentAsync(StudentId, AssignmentId, Ct)).ReturnsAsync(existing);

        var result = await _service.SubmitAsync(StudentId, AssignmentId, "", null);

        Assert.Same(existing, result);
        Assert.Equal(Now, result.Date);
        Assert.Null(result.Notes);
        Submissions.Verify(r => r.Add(It.IsAny<Submission>()), Times.Never);
    }

    [Fact]
    public async Task SubmitAsync_AfterEndDate_Throws()
    {
        SetupAssignment(Now.AddMinutes(-1));

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.SubmitAsync(StudentId, AssignmentId, "", null));
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task SubmitAsync_NotEnrolled_Throws()
    {
        SetupAssignment(Now.AddDays(1), enrolled: false);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.SubmitAsync(StudentId, AssignmentId, "", null));
    }

    [Fact]
    public async Task SubmitAsync_UnknownAssignment_Throws()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.SubmitAsync(StudentId, AssignmentId, "", null));
    }
}
