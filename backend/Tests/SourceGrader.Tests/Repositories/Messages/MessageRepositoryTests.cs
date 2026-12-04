using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Data.Repositories;
using SourceGrader.Tests.Fixtures;

namespace SourceGrader.Tests.Repositories.Messages;

/// <summary>
/// Repository tests for messages and the course-based contact queries, against a real database.
/// </summary>
public class MessageRepositoryTests(DatabaseFixture fixture) : RepositoryTestBase(fixture)
{
    private async Task<Message> AddAsync(User from, User to, string text, bool read = false)
    {
        var message = new Message { SenderId = from.Id, RecipientId = to.Id, Text = text, SentAt = DateTime.UtcNow, IsRead = read };
        Context.Messages.Add(message);
        await Context.SaveChangesAsync();
        return message;
    }

    [Fact]
    public async Task GetLatestPerConversation_ReturnsOneMessagePerPartnerNewestFirst()
    {
        var me = await Seed.UserAsync(Context);
        var a = await Seed.UserAsync(Context, UserRole.Instructor);
        var b = await Seed.UserAsync(Context, UserRole.Instructor);
        var stranger = await Seed.UserAsync(Context);
        await AddAsync(me, a, "a1");
        await AddAsync(me, b, "b1");
        await AddAsync(a, me, "a2");
        await AddAsync(stranger, a, "not mine");

        var latest = await new MessageRepository(NewContext()).GetLatestPerConversationAsync(me.Id);

        Assert.Equal(["a2", "b1"], latest.Select(m => m.Text));
        Assert.All(latest, m => Assert.NotNull(m.Sender.Username));
    }

    [Fact]
    public async Task GetConversation_IsOrderedFilteredByAfterIdAndLimitedToTheNewest()
    {
        var me = await Seed.UserAsync(Context);
        var prof = await Seed.UserAsync(Context, UserRole.Instructor);
        var other = await Seed.UserAsync(Context, UserRole.Instructor);
        var first = await AddAsync(me, prof, "1");
        await AddAsync(prof, me, "2");
        await AddAsync(me, other, "elsewhere");
        await AddAsync(me, prof, "3");
        var repo = new MessageRepository(NewContext());

        Assert.Equal(["1", "2", "3"], (await repo.GetConversationAsync(me.Id, prof.Id, null, 10)).Select(m => m.Text));
        Assert.Equal(["2", "3"], (await repo.GetConversationAsync(prof.Id, me.Id, first.Id, 10)).Select(m => m.Text));
        Assert.Equal(["2", "3"], (await repo.GetConversationAsync(me.Id, prof.Id, null, 2)).Select(m => m.Text));
    }

    [Fact]
    public async Task GetUnread_OnlyReturnsMessagesToTheRecipientFromTheSender()
    {
        var me = await Seed.UserAsync(Context);
        var prof = await Seed.UserAsync(Context, UserRole.Instructor);
        await AddAsync(prof, me, "unread");
        await AddAsync(prof, me, "read", read: true);
        await AddAsync(me, prof, "mine");

        var unread = await new MessageRepository(NewContext()).GetUnreadAsync(me.Id, prof.Id);

        Assert.Equal("unread", Assert.Single(unread).Text);
    }

    [Fact]
    public async Task Contacts_AreTheOppositeRoleInSharedCoursesOnly()
    {
        var prof = await Seed.UserAsync(Context, UserRole.Instructor);
        var otherProf = await Seed.UserAsync(Context, UserRole.Instructor);
        var student = await Seed.UserAsync(Context);
        var classmate = await Seed.UserAsync(Context);
        var course = await Seed.CourseAsync(Context, prof);
        var otherCourse = await Seed.CourseAsync(Context, otherProf);
        await Seed.EnrollAsync(Context, course, student);
        await Seed.EnrollAsync(Context, course, classmate);
        await Seed.EnrollAsync(Context, otherCourse, classmate);
        var repo = new CourseRepository(NewContext());

        Assert.Equal([prof.Id], (await repo.GetContactsAsync(student.Id, UserRole.Student)).Select(u => u.Id));
        Assert.Equal(2, (await repo.GetContactsAsync(classmate.Id, UserRole.Student)).Count);
        Assert.Equal(2, (await repo.GetContactsAsync(prof.Id, UserRole.Instructor)).Count);
        Assert.True(await repo.ShareCourseAsync(student.Id, prof.Id));
        Assert.False(await repo.ShareCourseAsync(student.Id, otherProf.Id));
    }

    [Fact]
    public async Task AnyForUser_AndDeletingAUserWithMessages_IsRestricted()
    {
        var me = await Seed.UserAsync(Context);
        var prof = await Seed.UserAsync(Context, UserRole.Instructor);
        await AddAsync(me, prof, "hi");
        var repo = new MessageRepository(NewContext());

        Assert.True(await repo.AnyForUserAsync(me.Id));
        Assert.True(await repo.AnyForUserAsync(prof.Id));
        Assert.False(await repo.AnyForUserAsync(9999));

        await using var db = NewContext();
        db.Users.Remove(await db.Users.SingleAsync(u => u.Id == me.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
