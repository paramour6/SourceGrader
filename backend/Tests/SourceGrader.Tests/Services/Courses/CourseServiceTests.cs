using Microsoft.Extensions.Logging;
using Moq;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Services.Courses;

/// <summary>
/// Unit tests for CourseService using a mocked unit of work.
/// </summary>
public class CourseServiceTests : ServiceTestBase
{
    private const int InstructorId = 1;
    private const int StudentId = 2;
    private const int CourseId = 10;

    private readonly Mock<ILogger<CourseService>> _logger = new();
    private readonly CourseService _service;

    /// <summary>
    /// Creates the service under test.
    /// </summary>
    public CourseServiceTests()
    {
        _service = new CourseService(UnitOfWork.Object, _logger.Object);
    }

    /// <summary>
    /// Makes the repository return a user with the given id and role.
    /// </summary>
    private User SetupUser(int id, UserRole role)
    {
        var user = Make.User(role);
        user.Id = id;
        Users.Setup(r => r.GetByIdAsync(id, Ct)).ReturnsAsync(user);
        return user;
    }

    /// <summary>
    /// Makes the repository return the course by id.
    /// </summary>
    private Course SetupCourse(int instructorId = InstructorId, string code = "ABC123")
    {
        var course = Make.Course(instructorId, code);
        course.Id = CourseId;
        Courses.Setup(r => r.GetByIdAsync(CourseId, Ct)).ReturnsAsync(course);
        return course;
    }

    /// <summary>
    /// Builds an unsaved course as submitted by a caller.
    /// </summary>
    private static Course NewCourse(string? code = null, string name = "Intro to Testing")
        => new() { Name = name, Description = "  Desc ", Code = code!, InstructorId = InstructorId };

    #region GetForUserAsync

    /// <summary>
    /// Makes the repository return the course together with its instructor.
    /// </summary>
    private Course SetupCourseWithInstructor(int instructorId = InstructorId)
    {
        var course = Make.Course(instructorId, "ABC123");
        course.Id = CourseId;
        Courses.Setup(r => r.GetWithInstructorAsync(CourseId, Ct)).ReturnsAsync(course);
        return course;
    }

    [Fact]
    public async Task GetForUserAsync_OwningInstructor_ReturnsCourse()
    {
        SetupUser(InstructorId, UserRole.Instructor);
        var course = SetupCourseWithInstructor();

        Assert.Same(course, await _service.GetForUserAsync(InstructorId, CourseId));
    }

    [Fact]
    public async Task GetForUserAsync_OtherInstructor_ThrowsForbidden()
    {
        SetupUser(99, UserRole.Instructor);
        SetupCourseWithInstructor();

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetForUserAsync(99, CourseId));
    }

    [Fact]
    public async Task GetForUserAsync_EnrolledStudent_ReturnsCourse()
    {
        SetupUser(StudentId, UserRole.Student);
        var course = SetupCourseWithInstructor();
        Courses.Setup(r => r.IsEnrolledAsync(CourseId, StudentId, Ct)).ReturnsAsync(true);

        Assert.Same(course, await _service.GetForUserAsync(StudentId, CourseId));
    }

    [Fact]
    public async Task GetForUserAsync_NotEnrolledStudent_ThrowsForbidden()
    {
        SetupUser(StudentId, UserRole.Student);
        SetupCourseWithInstructor();
        Courses.Setup(r => r.IsEnrolledAsync(CourseId, StudentId, Ct)).ReturnsAsync(false);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetForUserAsync(StudentId, CourseId));
    }

    [Fact]
    public async Task GetForUserAsync_UnknownCourse_ThrowsNotFound()
    {
        SetupUser(InstructorId, UserRole.Instructor);
        Courses.Setup(r => r.GetWithInstructorAsync(CourseId, Ct)).ReturnsAsync((Course?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetForUserAsync(InstructorId, CourseId));
    }

    #endregion

    #region Reads

    [Fact]
    public async Task Reads_DelegateToRepository()
    {
        var course = SetupCourse();
        Courses.Setup(r => r.GetAllAsync(Ct)).ReturnsAsync([course]);
        Courses.Setup(r => r.GetByInstructorIdAsync(InstructorId, Ct)).ReturnsAsync([course]);
        Courses.Setup(r => r.GetByStudentIdAsync(StudentId, Ct)).ReturnsAsync([course]);

        Assert.Same(course, await _service.GetByIdAsync(CourseId));
        Assert.Single(await _service.GetAllAsync());
        Assert.Single(await _service.GetForInstructorAsync(InstructorId));
        Assert.Single(await _service.GetForStudentAsync(StudentId));
    }

    [Fact]
    public async Task GetStudentsAsync_UnknownCourse_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetStudentsAsync(CourseId));
    }

    [Fact]
    public async Task GetStudentsAsync_ReturnsEnrolledStudents()
    {
        Courses.Setup(r => r.ExistsAsync(CourseId, Ct)).ReturnsAsync(true);
        Courses.Setup(r => r.GetStudentsAsync(CourseId, Ct)).ReturnsAsync([Make.User()]);

        Assert.Single(await _service.GetStudentsAsync(CourseId));
    }

    #endregion

    #region CreateAsync

    [Fact]
    public async Task CreateAsync_UnknownInstructor_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(NewCourse("ABC")));
    }

    [Fact]
    public async Task CreateAsync_StudentCreator_ThrowsForbidden()
    {
        SetupUser(InstructorId, UserRole.Student);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.CreateAsync(NewCourse("ABC")));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task CreateAsync_CustomCode_IsNormalizedAndSaved()
    {
        SetupUser(InstructorId, UserRole.Instructor);
        var input = NewCourse(" cst-451 ");
        input.Id = 77;

        var result = await _service.CreateAsync(input);

        Assert.Equal("CST-451", result.Code);
        Assert.Equal("Desc", result.Description);
        Assert.Equal(InstructorId, result.InstructorId);
        Assert.Equal(0, result.Id);
        Courses.Verify(r => r.Add(result), Times.Once);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task CreateAsync_BlankCode_GeneratesUnambiguousSixCharacterCode()
    {
        SetupUser(InstructorId, UserRole.Instructor);

        var result = await _service.CreateAsync(NewCourse(" "));

        Assert.Matches("^[A-HJ-NP-Z2-9]{6}$", result.Code);
    }

    [Fact]
    public async Task CreateAsync_GeneratedCodeCollision_RetriesWithNewCode()
    {
        SetupUser(InstructorId, UserRole.Instructor);
        Courses.SetupSequence(r => r.CodeExistsAsync(It.IsAny<string>(), Ct)).ReturnsAsync(true).ReturnsAsync(false);

        var result = await _service.CreateAsync(NewCourse());

        Assert.Equal(6, result.Code.Length);
        Courses.Verify(r => r.CodeExistsAsync(It.IsAny<string>(), Ct), Times.Exactly(2));
    }

    [Fact]
    public async Task CreateAsync_NoUniqueCodeFound_ThrowsConflictAndLogsError()
    {
        SetupUser(InstructorId, UserRole.Instructor);
        Courses.Setup(r => r.CodeExistsAsync(It.IsAny<string>(), Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(NewCourse()));

        VerifyLogged(_logger, LogLevel.Error);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task CreateAsync_DuplicateCustomCode_ThrowsConflict()
    {
        SetupUser(InstructorId, UserRole.Instructor);
        Courses.Setup(r => r.CodeExistsAsync("TAKEN", Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(NewCourse("taken")));

        VerifySaved(Times.Never());
    }

    [Theory]
    [InlineData("", "ABC")]
    [InlineData("Valid name", "has space")]
    [InlineData("Valid name", "under_score")]
    public async Task CreateAsync_InvalidNameOrCode_ThrowsInvalidRequest(string name, string code)
    {
        SetupUser(InstructorId, UserRole.Instructor);

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.CreateAsync(NewCourse(code, name)));
    }

    [Fact]
    public async Task CreateAsync_TooLongCodeOrName_ThrowsInvalidRequest()
    {
        SetupUser(InstructorId, UserRole.Instructor);

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.CreateAsync(NewCourse(new string('A', 51))));
        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.CreateAsync(NewCourse("ABC", new string('x', 201))));
    }

    [Fact]
    public async Task CreateAsync_ConcurrentDuplicateCode_ThrowsConflictAndLogsWarning()
    {
        SetupUser(InstructorId, UserRole.Instructor);
        SetupSaveThrowsUniqueViolation();

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(NewCourse("ABC")));

        VerifyLogged(_logger, LogLevel.Warning);
    }

    #endregion

    #region UpdateAsync

    [Fact]
    public async Task UpdateAsync_UnknownCourse_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(InstructorId, NewCourse("ABC")));
    }

    [Fact]
    public async Task UpdateAsync_AnotherInstructorsCourse_ThrowsForbidden()
    {
        SetupCourse(instructorId: 99);
        var input = NewCourse("ABC");
        input.Id = CourseId;

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.UpdateAsync(InstructorId, input));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task UpdateAsync_CopiesDetailsButNotInstructor()
    {
        var existing = SetupCourse();
        var input = NewCourse("new-code", "New Name");
        input.Id = CourseId;
        input.InstructorId = 99;
        input.Department = " Math ";

        var result = await _service.UpdateAsync(InstructorId, input);

        Assert.Same(existing, result);
        Assert.Equal(("New Name", "NEW-CODE", "Math", InstructorId), (result.Name, result.Code, result.Department, result.InstructorId));
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task UpdateAsync_UnchangedCode_SkipsUniquenessCheck()
    {
        SetupCourse(code: "ABC123");
        var input = NewCourse("abc123");
        input.Id = CourseId;

        await _service.UpdateAsync(InstructorId, input);

        Courses.Verify(r => r.CodeExistsAsync(It.IsAny<string>(), Ct), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ChangedCodeAlreadyUsed_ThrowsConflict()
    {
        SetupCourse(code: "ABC123");
        Courses.Setup(r => r.CodeExistsAsync("OTHER", Ct)).ReturnsAsync(true);
        var input = NewCourse("other");
        input.Id = CourseId;

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(InstructorId, input));

        VerifySaved(Times.Never());
    }

    [Theory]
    [InlineData("", "ABC")]
    [InlineData("Name", "")]
    public async Task UpdateAsync_InvalidNameOrBlankCode_ThrowsInvalidRequest(string name, string code)
    {
        SetupCourse();
        var input = NewCourse(code, name);
        input.Id = CourseId;

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.UpdateAsync(InstructorId, input));
    }

    [Fact]
    public async Task UpdateAsync_ConcurrentDuplicateCode_ThrowsConflictAndLogsWarning()
    {
        SetupCourse(code: "ABC123");
        SetupSaveThrowsUniqueViolation();
        var input = NewCourse("NEWCODE");
        input.Id = CourseId;

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(InstructorId, input));

        VerifyLogged(_logger, LogLevel.Warning);
    }

    #endregion

    #region DeleteAsync

    [Fact]
    public async Task DeleteAsync_UnknownOrForeignCourse_ThrowsNotFoundOrForbidden()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(InstructorId, CourseId));

        SetupCourse(instructorId: 99);
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.DeleteAsync(InstructorId, CourseId));
    }

    [Fact]
    public async Task DeleteAsync_CourseWithAssignments_ThrowsConflict()
    {
        SetupCourse();
        Assignments.Setup(r => r.GetByCourseIdAsync(CourseId, Ct)).ReturnsAsync([new Assignment()]);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(InstructorId, CourseId));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task DeleteAsync_EmptyCourse_RemovesAndSaves()
    {
        var course = SetupCourse();
        Assignments.Setup(r => r.GetByCourseIdAsync(CourseId, Ct)).ReturnsAsync([]);

        await _service.DeleteAsync(InstructorId, CourseId);

        Courses.Verify(r => r.Remove(course), Times.Once);
        VerifySaved(Times.Once());
    }

    #endregion

    #region JoinByCodeAsync

    [Fact]
    public async Task JoinByCodeAsync_UnknownStudent_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.JoinByCodeAsync(StudentId, "ABC123"));
    }

    [Fact]
    public async Task JoinByCodeAsync_InstructorJoining_ThrowsForbidden()
    {
        SetupUser(StudentId, UserRole.Instructor);

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.JoinByCodeAsync(StudentId, "ABC123"));
    }

    [Fact]
    public async Task JoinByCodeAsync_BlankCode_ThrowsInvalidRequest()
    {
        SetupUser(StudentId, UserRole.Student);

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.JoinByCodeAsync(StudentId, "  "));
    }

    [Fact]
    public async Task JoinByCodeAsync_UnknownCode_ThrowsNotFound()
    {
        SetupUser(StudentId, UserRole.Student);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.JoinByCodeAsync(StudentId, "NOPE"));
    }

    [Fact]
    public async Task JoinByCodeAsync_AlreadyEnrolled_ThrowsConflict()
    {
        SetupUser(StudentId, UserRole.Student);
        Courses.Setup(r => r.GetByCodeAsync("ABC123", Ct)).ReturnsAsync(Make.Course(InstructorId, "ABC123"));
        Courses.Setup(r => r.IsEnrolledAsync(It.IsAny<int>(), StudentId, Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.JoinByCodeAsync(StudentId, "ABC123"));

        Courses.Verify(r => r.EnrollStudent(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task JoinByCodeAsync_ValidCode_IsCaseInsensitiveAndEnrollsStudent()
    {
        SetupUser(StudentId, UserRole.Student);
        var course = Make.Course(InstructorId, "ABC123");
        course.Id = CourseId;
        Courses.Setup(r => r.GetByCodeAsync("ABC123", Ct)).ReturnsAsync(course);
        var enrollment = new StudentCourse { CourseId = CourseId, StudentId = StudentId };
        Courses.Setup(r => r.EnrollStudent(CourseId, StudentId)).Returns(enrollment);

        var result = await _service.JoinByCodeAsync(StudentId, " abc123 ");

        Assert.Same(enrollment, result);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task JoinByCodeAsync_ConcurrentEnrollment_ThrowsConflictAndLogsWarning()
    {
        SetupUser(StudentId, UserRole.Student);
        var course = Make.Course(InstructorId, "ABC123");
        course.Id = CourseId;
        Courses.Setup(r => r.GetByCodeAsync("ABC123", Ct)).ReturnsAsync(course);
        SetupSaveThrowsUniqueViolation();

        await Assert.ThrowsAsync<ConflictException>(() => _service.JoinByCodeAsync(StudentId, "ABC123"));

        VerifyLogged(_logger, LogLevel.Warning);
    }

    #endregion

    #region LeaveAsync

    [Fact]
    public async Task LeaveAsync_NotEnrolled_ThrowsNotFoundWithoutSaving()
    {
        Courses.Setup(r => r.UnenrollStudentAsync(CourseId, StudentId, Ct)).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.LeaveAsync(StudentId, CourseId));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task LeaveAsync_Enrolled_Saves()
    {
        Courses.Setup(r => r.UnenrollStudentAsync(CourseId, StudentId, Ct)).ReturnsAsync(true);

        await _service.LeaveAsync(StudentId, CourseId);

        VerifySaved(Times.Once());
    }

    #endregion
}
