using Moq;
using SourceGrader.Api.Services;
using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Services.Messages;

/// <summary>
/// Unit tests for MessageService using a mocked unit of work and a fixed clock.
/// </summary>
public class MessageServiceTests : ServiceTestBase
{
    private static readonly DateTime Now = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly User _student = Make.User(UserRole.Student);
    private readonly User _instructor = Make.User(UserRole.Instructor);
    private readonly User _otherStudent = Make.User(UserRole.Student);
    private readonly MessageService _service;

    /// <summary>
    /// A time provider that always returns the same UTC time.
    /// </summary>
    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow);
    }

    /// <summary>
    /// Creates the service and makes the three users known to the mocked repositories.
    /// </summary>
    public MessageServiceTests()
    {
        _student.Id = 1;
        _instructor.Id = 2;
        _otherStudent.Id = 3;
        foreach (var user in new[] { _student, _instructor, _otherStudent })
        {
            Users.Setup(r => r.GetByIdAsync(user.Id, Ct)).ReturnsAsync(user);
            Users.Setup(r => r.ExistsAsync(user.Id, Ct)).ReturnsAsync(true);
        }

        Courses.Setup(r => r.ShareCourseAsync(1, 2, Ct)).ReturnsAsync(true);
        _service = new MessageService(UnitOfWork.Object, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task SendAsync_TrimsAndStoresUnreadMessageInBothDirections()
    {
        var fromStudent = await _service.SendAsync(1, 2, "  hi professor ");
        var fromInstructor = await _service.SendAsync(2, 1, "hello");

        Assert.Equal(("hi professor", false, Now), (fromStudent.Text, fromStudent.IsRead, fromStudent.SentAt));
        Assert.Equal((2, 1), (fromInstructor.SenderId, fromInstructor.RecipientId));
        Messages.Verify(r => r.Add(It.IsAny<Message>()), Times.Exactly(2));
        VerifySaved(Times.Exactly(2));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_BlankText_Throws(string text)
        => await Assert.ThrowsAsync<InvalidRequestException>(() => _service.SendAsync(1, 2, text));

    [Fact]
    public async Task SendAsync_ExactlyMaxLengthIsAllowed_OneMoreThrows()
    {
        await _service.SendAsync(1, 2, new string('a', IMessageService.MaxLength));
        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.SendAsync(1, 2, new string('a', IMessageService.MaxLength + 1)));
    }

    [Fact]
    public async Task SendAsync_ToSelfSameRoleOrWithoutSharedCourse_IsRejected()
    {
        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.SendAsync(1, 1, "hi"));
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.SendAsync(1, 3, "hi"));
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.SendAsync(3, 2, "hi"));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.SendAsync(1, 99, "hi"));
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task GetMessagesAsync_MarksReceivedMessagesRead()
    {
        var incoming = new Message { Id = 5, SenderId = 2, RecipientId = 1 };
        var outgoing = new Message { Id = 6, SenderId = 1, RecipientId = 2 };
        Messages.Setup(r => r.GetConversationAsync(1, 2, null, It.IsAny<int>(), Ct)).ReturnsAsync([incoming, outgoing]);
        var tracked = new Message { Id = 5, SenderId = 2, RecipientId = 1 };
        Messages.Setup(r => r.GetUnreadAsync(1, 2, Ct)).ReturnsAsync([tracked]);

        var result = await _service.GetMessagesAsync(1, 2, null);

        Assert.True(tracked.IsRead);
        Assert.True(result[0].IsRead);
        Assert.False(result[1].IsRead);
        VerifySaved(Times.Once());
    }

    [Fact]
    public async Task UserService_DeletingAUserWithMessages_IsAConflict()
    {
        Messages.Setup(r => r.AnyForUserAsync(1, Ct)).ReturnsAsync(true);
        var users = new UserService(UnitOfWork.Object, new Moq.Mock<Microsoft.AspNetCore.Identity.IPasswordHasher<User>>().Object, new Moq.Mock<Microsoft.Extensions.Logging.ILogger<UserService>>().Object);

        await Assert.ThrowsAsync<ConflictException>(() => users.DeleteAsync(1));
        VerifySaved(Times.Never());
    }

    [Fact]
    public async Task GetMessagesAsync_NothingUnread_DoesNotSave()
    {
        Messages.Setup(r => r.GetConversationAsync(1, 2, 4, It.IsAny<int>(), Ct)).ReturnsAsync([]);
        Messages.Setup(r => r.GetUnreadAsync(1, 2, Ct)).ReturnsAsync([]);

        Assert.Empty(await _service.GetMessagesAsync(1, 2, 4));
        VerifySaved(Times.Never());
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetMessagesAsync(1, 99, null));
    }
}
