using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Services.Users;

/// <summary>
/// Unit tests for UserService using a mocked unit of work and password hasher.
/// </summary>
public class UserServiceTests : ServiceTestBase
{
    private const string ValidPassword = "Passw0rd!";

    private readonly Mock<IPasswordHasher<User>> _hasher = new();
    private readonly Mock<ILogger<UserService>> _logger = new();
    private readonly UserService _service;

    /// <summary>
    /// Invalid registration inputs, each with the password to use.
    /// </summary>
    public static TheoryData<string, Action<User>, string> InvalidRegistrations => new()
    {
        { "blank first name", u => u.FirstName = " ", ValidPassword },
        { "blank last name", u => u.LastName = "", ValidPassword },
        { "blank username", u => u.Username = " ", ValidPassword },
        { "username with @", u => u.Username = "a@b", ValidPassword },
        { "username with space", u => u.Username = "a b", ValidPassword },
        { "long first name", u => u.FirstName = new string('x', 101), ValidPassword },
        { "invalid email", u => u.EmailAddress = "not-an-email", ValidPassword },
        { "undefined role", u => u.Role = (UserRole)99, ValidPassword },
        { "short password", u => { }, "short" },
        { "long password", u => { }, new string('x', 129) },
    };

    /// <summary>
    /// Creates the service under test with a fake password hasher.
    /// </summary>
    public UserServiceTests()
    {
        _hasher.Setup(h => h.HashPassword(It.IsAny<User>(), It.IsAny<string>())).Returns<User, string>((_, p) => $"hashed:{p}");
        _service = new UserService(UnitOfWork.Object, _hasher.Object, _logger.Object);
    }

    /// <summary>
    /// Makes the hasher return the given verification result.
    /// </summary>
    private void SetupVerify(PasswordVerificationResult result)
        => _hasher.Setup(h => h.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>())).Returns(result);

    /// <summary>
    /// Makes the repository return a user with the given id and role.
    /// </summary>
    private User SetupExistingUser(int id = 1, UserRole role = UserRole.Student)
    {
        var user = Make.User(role);
        user.Id = id;
        Users.Setup(r => r.GetByIdAsync(id, Ct)).ReturnsAsync(user);
        return user;
    }

    #region Passthrough reads

    [Fact]
    public async Task GetByUsernameAsync_TrimsInput()
    {
        var user = Make.User();
        Users.Setup(r => r.GetByUsernameAsync("alice", Ct)).ReturnsAsync(user);

        Assert.Same(user, await _service.GetByUsernameAsync("  alice "));
    }

    [Fact]
    public async Task GetAllAndGetById_DelegateToRepository()
    {
        var user = SetupExistingUser();
        Users.Setup(r => r.GetAllAsync(Ct)).ReturnsAsync([user]);

        Assert.Same(user, Assert.Single(await _service.GetAllAsync()));
        Assert.Same(user, await _service.GetByIdAsync(1));
    }

    #endregion

    #region RegisterAsync

    [Fact]
    public async Task RegisterAsync_Student_NormalizesFieldsHashesPasswordAndSaves()
    {
        var input = new User
        {
            FirstName = " Ada ", LastName = " Lovelace ", Username = " ada ", EmailAddress = " Ada@Example.COM ",
            Role = UserRole.Student, Major = " Math ", Department = "Ignored", PasswordHash = "client-supplied", Id = 99,
        };

        var result = await _service.RegisterAsync(input, ValidPassword);

        Assert.Equal(("Ada", "Lovelace", "ada", "ada@example.com"), (result.FirstName, result.LastName, result.Username, result.EmailAddress));
        Assert.Equal("Math", result.Major);
        Assert.Null(result.Department);
        Assert.Equal($"hashed:{ValidPassword}", result.PasswordHash);
        Assert.Equal(0, result.Id);
        Users.Verify(r => r.Add(result), Times.Once);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task RegisterAsync_Instructor_KeepsDepartmentAndDropsMajor()
    {
        var input = Make.User(UserRole.Instructor);
        input.Major = "Ignored";

        var result = await _service.RegisterAsync(input, ValidPassword);

        Assert.Equal("Computer Science", result.Department);
        Assert.Null(result.Major);
    }

    [Theory]
    [MemberData(nameof(InvalidRegistrations))]
    public async Task RegisterAsync_InvalidInput_ThrowsInvalidRequestAndSavesNothing(string _, Action<User> mutate, string password)
    {
        var input = Make.User();
        mutate(input);

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.RegisterAsync(input, password));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task RegisterAsync_DuplicateUsername_ThrowsConflict()
    {
        Users.Setup(r => r.UsernameExistsAsync(It.IsAny<string>(), Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(Make.User(), ValidPassword));

        Users.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsConflict()
    {
        Users.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(Make.User(), ValidPassword));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task RegisterAsync_ConcurrentDuplicate_ThrowsConflictAndLogsWarning()
    {
        SetupSaveThrowsUniqueViolation();

        await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(Make.User(), ValidPassword));

        VerifyLogged(_logger, LogLevel.Warning);
    }

    #endregion

    #region AuthenticateAsync

    [Fact]
    public async Task AuthenticateAsync_ByUsername_ReturnsUser()
    {
        var user = Make.User(username: "ada");
        Users.Setup(r => r.GetByUsernameAsync("ada", Ct)).ReturnsAsync(user);
        SetupVerify(PasswordVerificationResult.Success);

        Assert.Same(user, await _service.AuthenticateAsync(" ada ", ValidPassword));
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task AuthenticateAsync_ByEmail_NormalizesEmail()
    {
        var user = Make.User();
        Users.Setup(r => r.GetByEmailAsync("ada@example.com", Ct)).ReturnsAsync(user);
        SetupVerify(PasswordVerificationResult.Success);

        Assert.Same(user, await _service.AuthenticateAsync("Ada@Example.com", ValidPassword));
    }

    [Theory]
    [InlineData("", ValidPassword)]
    [InlineData("ada", "")]
    public async Task AuthenticateAsync_MissingCredentials_ThrowsUnauthorizedWithoutLookup(string identifier, string password)
    {
        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.AuthenticateAsync(identifier, password));

        Users.Verify(r => r.GetByUsernameAsync(It.IsAny<string>(), Ct), Times.Never);
    }

    [Fact]
    public async Task AuthenticateAsync_UnknownUserAndWrongPassword_ThrowSameMessage()
    {
        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.AuthenticateAsync("ghost", ValidPassword));

        Users.Setup(r => r.GetByUsernameAsync("ada", Ct)).ReturnsAsync(Make.User());
        SetupVerify(PasswordVerificationResult.Failed);
        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.AuthenticateAsync("ada", "wrong"));

        Assert.Equal(unknown.Message, wrongPassword.Message);
    }

    [Fact]
    public async Task AuthenticateAsync_RehashNeeded_StoresNewHash()
    {
        var user = Make.User(username: "ada");
        Users.Setup(r => r.GetByUsernameAsync("ada", Ct)).ReturnsAsync(user);
        SetupVerify(PasswordVerificationResult.SuccessRehashNeeded);

        await _service.AuthenticateAsync("ada", ValidPassword);

        Assert.Equal($"hashed:{ValidPassword}", user.PasswordHash);
        VerifySaved(Times.Once());
    }

    #endregion

    #region UpdateAsync

    [Fact]
    public async Task UpdateAsync_UnknownUser_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(Make.User()));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesProfileButKeepsRoleAndPasswordHash()
    {
        var existing = SetupExistingUser(role: UserRole.Instructor);
        existing.PasswordHash = "original";
        var input = new User
        {
            Id = 1, FirstName = " New ", LastName = "Name", Username = "newname", EmailAddress = "NEW@example.com",
            Role = UserRole.Student, Department = " Physics ", Major = "Ignored", PasswordHash = "tampered",
        };

        var result = await _service.UpdateAsync(input);

        Assert.Same(existing, result);
        Assert.Equal(("New", "newname", "new@example.com", "Physics"), (result.FirstName, result.Username, result.EmailAddress, result.Department));
        Assert.Null(result.Major);
        Assert.Equal(UserRole.Instructor, result.Role);
        Assert.Equal("original", result.PasswordHash);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task UpdateAsync_KeepingOwnUsernameAndEmail_IsAllowed()
    {
        var existing = SetupExistingUser();
        Users.Setup(r => r.GetByUsernameAsync(existing.Username, Ct)).ReturnsAsync(existing);
        Users.Setup(r => r.GetByEmailAsync(existing.EmailAddress, Ct)).ReturnsAsync(existing);

        await _service.UpdateAsync(existing);

        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task UpdateAsync_UsernameOrEmailOwnedByAnotherUser_ThrowsConflict()
    {
        var existing = SetupExistingUser();
        var other = Make.User();
        other.Id = 2;
        var input = Make.User();
        input.Id = existing.Id;

        Users.Setup(r => r.GetByUsernameAsync(input.Username, Ct)).ReturnsAsync(other);
        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(input));

        Users.Setup(r => r.GetByUsernameAsync(input.Username, Ct)).ReturnsAsync((User?)null);
        Users.Setup(r => r.GetByEmailAsync(input.EmailAddress, Ct)).ReturnsAsync(other);
        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(input));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task UpdateAsync_InvalidProfile_ThrowsInvalidRequest()
    {
        var existing = SetupExistingUser();
        var input = Make.User();
        input.Id = existing.Id;
        input.EmailAddress = "bad";

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.UpdateAsync(input));
    }

    [Fact]
    public async Task UpdateAsync_ConcurrentDuplicate_ThrowsConflictAndLogsWarning()
    {
        var existing = SetupExistingUser();
        SetupSaveThrowsUniqueViolation();
        var input = Make.User();
        input.Id = existing.Id;

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(input));

        VerifyLogged(_logger, LogLevel.Warning);
    }

    #endregion

    #region ChangePasswordAsync

    [Fact]
    public async Task ChangePasswordAsync_UnknownUser_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ChangePasswordAsync(1, "old", ValidPassword));
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsUnauthorized()
    {
        SetupExistingUser();
        SetupVerify(PasswordVerificationResult.Failed);

        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.ChangePasswordAsync(1, "wrong", ValidPassword));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task ChangePasswordAsync_WeakNewPassword_ThrowsInvalidRequest()
    {
        SetupExistingUser();
        SetupVerify(PasswordVerificationResult.Success);

        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.ChangePasswordAsync(1, "old", "short"));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task ChangePasswordAsync_Valid_StoresNewHash()
    {
        var user = SetupExistingUser();
        SetupVerify(PasswordVerificationResult.Success);

        await _service.ChangePasswordAsync(1, "old", ValidPassword);

        Assert.Equal($"hashed:{ValidPassword}", user.PasswordHash);
        VerifySaved(Times.Once());
    }

    #endregion

    #region DeleteAsync

    [Fact]
    public async Task DeleteAsync_UnknownUser_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(1));
    }

    [Fact]
    public async Task DeleteAsync_InstructorWithCourses_ThrowsConflict()
    {
        SetupExistingUser(role: UserRole.Instructor);
        Courses.Setup(r => r.GetByInstructorIdAsync(1, Ct)).ReturnsAsync([new Course()]);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(1));

        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task DeleteAsync_StudentWithSubmissions_ThrowsConflict()
    {
        SetupExistingUser();
        Submissions.Setup(r => r.AnyForStudentAsync(1, Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(1));

        VerifySaved(Times.Never());
    }

    [Theory]
    [InlineData(UserRole.Student)]
    [InlineData(UserRole.Instructor)]
    public async Task DeleteAsync_WithoutDependents_RemovesAndSaves(UserRole role)
    {
        var user = SetupExistingUser(role: role);
        Courses.Setup(r => r.GetByInstructorIdAsync(1, Ct)).ReturnsAsync([]);

        await _service.DeleteAsync(1);

        Users.Verify(r => r.Remove(user), Times.Once);
        VerifySaved(Times.Once());
    }

    #endregion
}
