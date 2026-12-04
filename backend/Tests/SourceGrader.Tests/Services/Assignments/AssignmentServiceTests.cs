using Microsoft.Extensions.Logging;
using Moq;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Services.Assignments;

/// <summary>
/// Unit tests for AssignmentService using a mocked unit of work.
/// </summary>
public class AssignmentServiceTests : ServiceTestBase
{
    private const int InstructorId = 1;
    private const int CourseId = 10;
    private const int AssignmentId = 20;
    private const int RubricId = 30;

    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly Mock<ILogger<AssignmentService>> _logger = new();
    private readonly AssignmentService _service;

    /// <summary>
    /// Date kinds that must be normalized to UTC.
    /// </summary>
    public static TheoryData<DateTimeKind> NonUtcKinds => new() { DateTimeKind.Local, DateTimeKind.Unspecified };

    /// <summary>
    /// Creates the service under test.
    /// </summary>
    public AssignmentServiceTests()
    {
        _service = new AssignmentService(UnitOfWork.Object, _logger.Object);
    }

    /// <summary>
    /// Makes the repository return the course by id.
    /// </summary>
    private Course SetupCourse(int instructorId = InstructorId)
    {
        var course = Make.Course(instructorId);
        course.Id = CourseId;
        Courses.Setup(r => r.GetByIdAsync(CourseId, Ct)).ReturnsAsync(course);
        return course;
    }

    /// <summary>
    /// Makes the repository return an existing assignment by id.
    /// </summary>
    private Assignment SetupExistingAssignment(int? rubricId = null)
    {
        var assignment = Make.Assignment(CourseId, rubricId: rubricId);
        assignment.Id = AssignmentId;
        Assignments.Setup(r => r.GetByIdAsync(AssignmentId, Ct)).ReturnsAsync(assignment);
        return assignment;
    }

    /// <summary>
    /// Builds an unsaved assignment as submitted by a caller.
    /// </summary>
    private static Assignment Input(int id = 0, string name = "  HW 1 ", int? rubricId = null) => new()
    {
        Id = id,
        Name = name,
        Description = " Do it ",
        StartDate = Start,
        EndDate = Start.AddDays(7),
        CourseId = CourseId,
        RubricId = rubricId,
    };

    /// <summary>
    /// Makes the repositories report whether the rubric exists and is in use.
    /// </summary>
    private void SetupRubric(bool exists = true, bool inUse = false)
    {
        Rubrics.Setup(r => r.ExistsAsync(RubricId, Ct)).ReturnsAsync(exists);
        Assignments.Setup(r => r.IsRubricInUseAsync(RubricId, It.IsAny<int?>(), Ct)).ReturnsAsync(inUse);
    }

    #region Reads

    [Fact]
    public async Task GetByIdAndGetForStudent_DelegateToRepository()
    {
        var assignment = SetupExistingAssignment();
        Assignments.Setup(r => r.GetByStudentIdAsync(5, Ct)).ReturnsAsync([assignment]);

        Assert.Same(assignment, await _service.GetByIdAsync(AssignmentId));
        Assert.Single(await _service.GetForStudentAsync(5));
    }

    [Fact]
    public async Task GetForCourseAsync_UnknownCourse_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetForCourseAsync(CourseId));
    }

    [Fact]
    public async Task GetForCourseAsync_ReturnsCourseAssignments()
    {
        Courses.Setup(r => r.ExistsAsync(CourseId, Ct)).ReturnsAsync(true);
        Assignments.Setup(r => r.GetByCourseIdAsync(CourseId, Ct)).ReturnsAsync([new Assignment()]);

        Assert.Single(await _service.GetForCourseAsync(CourseId));
    }

    [Fact]
    public async Task GetReadyForReviewAsync_PassesCourseAndInstructorFilters()
    {
        Assignments.Setup(r => r.GetEndedAsync(CourseId, InstructorId, Ct)).ReturnsAsync([new Assignment()]);

        Assert.Single(await _service.GetReadyForReviewAsync(InstructorId, CourseId));
    }

    #endregion

    #region CreateAsync

    [Fact]
    public async Task CreateAsync_UnknownCourse_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(InstructorId, Input()));
    }

    [Fact]
    public async Task CreateAsync_AnotherInstructorsCourse_ThrowsForbidden()
    {
        SetupCourse(instructorId: 99);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.CreateAsync(InstructorId, Input()));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task CreateAsync_Valid_TrimsFieldsIgnoresIdAndSaves()
    {
        SetupCourse();

        var result = await _service.CreateAsync(InstructorId, Input(id: 55));

        Assert.Equal(("HW 1", "Do it", CourseId, 0), (result.Name, result.Description, result.CourseId, result.Id));
        Assignments.Verify(r => r.Add(result), Times.Once);
        VerifySaved(Times.Once());
    }

    [Theory]
    [MemberData(nameof(NonUtcKinds))]
    public async Task CreateAsync_NormalizesDatesToUtc(DateTimeKind kind)
    {
        SetupCourse();
        var input = Input();
        input.StartDate = DateTime.SpecifyKind(new DateTime(2026, 3, 1, 8, 0, 0), kind);
        input.EndDate = DateTime.SpecifyKind(new DateTime(2026, 3, 8, 8, 0, 0), kind);

        var result = await _service.CreateAsync(InstructorId, input);

        Assert.Equal(DateTimeKind.Utc, result.StartDate.Kind);
        Assert.Equal(DateTimeKind.Utc, result.EndDate.Kind);
        var expectedStart = kind == DateTimeKind.Local ? input.StartDate.ToUniversalTime() : new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);
        Assert.Equal(expectedStart, result.StartDate);
    }

    [Theory]
    [InlineData("", 7)]
    [InlineData("Name", 0)]
    [InlineData("Name", -1)]
    public async Task CreateAsync_BlankNameOrEndNotAfterStart_ThrowsInvalidRequest(string name, int daysAfterStart)
    {
        SetupCourse();
        var input = Input(name: name);
        input.EndDate = Start.AddDays(daysAfterStart);

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.CreateAsync(InstructorId, input));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task CreateAsync_TooLongName_ThrowsInvalidRequest()
    {
        SetupCourse();

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.CreateAsync(InstructorId, Input(name: new string('x', 201))));
    }

    [Fact]
    public async Task CreateAsync_UnknownRubric_ThrowsInvalidRequest()
    {
        SetupCourse();
        SetupRubric(exists: false);

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.CreateAsync(InstructorId, Input(rubricId: RubricId)));
    }

    [Fact]
    public async Task CreateAsync_RubricAlreadyUsed_ThrowsConflict()
    {
        SetupCourse();
        SetupRubric(inUse: true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(InstructorId, Input(rubricId: RubricId)));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task CreateAsync_AvailableRubric_IsAttached()
    {
        SetupCourse();
        SetupRubric();

        var result = await _service.CreateAsync(InstructorId, Input(rubricId: RubricId));

        Assert.Equal(RubricId, result.RubricId);
    }

    [Fact]
    public async Task CreateAsync_ConcurrentRubricAttach_ThrowsConflictAndLogsWarning()
    {
        SetupCourse();
        SetupRubric();
        SetupSaveThrowsUniqueViolation();

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(InstructorId, Input(rubricId: RubricId)));

        VerifyLogged(_logger, LogLevel.Warning);
    }

    #endregion

    #region UpdateAsync

    [Fact]
    public async Task UpdateAsync_UnknownAssignment_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(InstructorId, Input(AssignmentId)));
    }

    [Fact]
    public async Task UpdateAsync_AnotherInstructorsCourse_ThrowsForbidden()
    {
        SetupExistingAssignment();
        SetupCourse(instructorId: 99);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.UpdateAsync(InstructorId, Input(AssignmentId)));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFieldsButNotCourse()
    {
        var existing = SetupExistingAssignment();
        SetupCourse();
        var input = Input(AssignmentId);
        input.CourseId = 999;

        var result = await _service.UpdateAsync(InstructorId, input);

        Assert.Same(existing, result);
        Assert.Equal(("HW 1", "Do it", CourseId), (result.Name, result.Description, result.CourseId));
        Assert.Equal(Start.AddDays(7), result.EndDate);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task UpdateAsync_EndNotAfterStart_ThrowsInvalidRequest()
    {
        SetupExistingAssignment();
        SetupCourse();
        var input = Input(AssignmentId);
        input.EndDate = input.StartDate;

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.UpdateAsync(InstructorId, input));
    }

    [Fact]
    public async Task UpdateAsync_UnchangedRubric_SkipsRubricAndSubmissionChecks()
    {
        SetupExistingAssignment(rubricId: RubricId);
        SetupCourse();

        await _service.UpdateAsync(InstructorId, Input(AssignmentId, rubricId: RubricId));

        Submissions.Verify(r => r.AnyForAssignmentAsync(It.IsAny<int>(), Ct), Times.Never);
        Rubrics.Verify(r => r.ExistsAsync(It.IsAny<int>(), Ct), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_RubricChangeWithSubmissions_ThrowsConflict()
    {
        SetupExistingAssignment();
        SetupCourse();
        Submissions.Setup(r => r.AnyForAssignmentAsync(AssignmentId, Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(InstructorId, Input(AssignmentId, rubricId: RubricId)));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task UpdateAsync_RubricChange_ValidatesRubricExcludingItself()
    {
        var existing = SetupExistingAssignment();
        SetupCourse();
        SetupRubric();

        await _service.UpdateAsync(InstructorId, Input(AssignmentId, rubricId: RubricId));

        Assert.Equal(RubricId, existing.RubricId);
        Assignments.Verify(r => r.IsRubricInUseAsync(RubricId, AssignmentId, Ct), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_RubricAlreadyUsedElsewhere_ThrowsConflict()
    {
        SetupExistingAssignment();
        SetupCourse();
        SetupRubric(inUse: true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(InstructorId, Input(AssignmentId, rubricId: RubricId)));
    }

    #endregion

    #region DeleteAsync

    [Fact]
    public async Task DeleteAsync_UnknownAssignment_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(InstructorId, AssignmentId));
    }

    [Fact]
    public async Task DeleteAsync_AnotherInstructorsCourse_ThrowsForbidden()
    {
        SetupExistingAssignment();
        SetupCourse(instructorId: 99);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.DeleteAsync(InstructorId, AssignmentId));
    }

    [Fact]
    public async Task DeleteAsync_WithSubmissions_ThrowsConflict()
    {
        SetupExistingAssignment();
        SetupCourse();
        Submissions.Setup(r => r.AnyForAssignmentAsync(AssignmentId, Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(InstructorId, AssignmentId));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task DeleteAsync_WithoutSubmissions_RemovesAndSaves()
    {
        var assignment = SetupExistingAssignment();
        SetupCourse();

        await _service.DeleteAsync(InstructorId, AssignmentId);

        Assignments.Verify(r => r.Remove(assignment), Times.Once);
        VerifySaved(Times.Once());
    }

    #endregion
}
