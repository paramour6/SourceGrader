using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SourceGrader.Api.Dtos;
using SourceGrader.Core.Entities;
using SourceGrader.Tests.Fixtures;
using SourceGrader.Tests.Integration;

namespace SourceGrader.Tests.Component;

/// <summary>
/// The messaging flow: controllers + services + repositories + database for a student and an instructor.
/// </summary>
public class MessagingComponentTests(DatabaseFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task CT10_StudentAndInstructorConverse_ReadStatusContactsAndRulesWorkAcrossLayers()
    {
        var prof = await SignUpAsync(UserRole.Instructor, firstName: "John", lastName: "Smith");
        var student = await SignUpAsync(UserRole.Student, firstName: "Sam", lastName: "Lee");
        var classmate = await SignUpAsync(UserRole.Student);
        var outsider = await SignUpAsync(UserRole.Instructor);
        var course = await CreateCourseAsync(prof);
        await JoinCourseAsync(student, course.Code!);
        await JoinCourseAsync(classmate, course.Code!);

        var contacts = await ReadAsync<List<ContactDto>>(await student.Client.GetAsync("/api/messages/contacts"));
        Assert.Equal(["John Smith"], contacts.Select(c => c.Name));
        Assert.Equal(2, (await ReadAsync<List<ContactDto>>(await prof.Client.GetAsync("/api/messages/contacts"))).Count);
        Assert.Empty(await ReadAsync<List<ConversationDto>>(await student.Client.GetAsync("/api/messages/conversations")));

        var url = $"/api/messages/conversations/{prof.User.Id}";
        var sent = await student.Client.PostAsJsonAsync(url, new { text = "  hi professor im confused  " }, Json);
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var first = await ReadAsync<MessageDto>(sent);
        Assert.Equal(("Sam Lee", "John Smith", false, "hi professor im confused"), (first.SenderName, first.RecipientName, first.IsRead, first.Text));
        Assert.Equal(DateTimeKind.Utc, first.SentAt.ToUniversalTime().Kind);

        // The instructor sees it as a conversation; opening it marks it read.
        var inbox = await ReadAsync<List<ConversationDto>>(await prof.Client.GetAsync("/api/messages/conversations"));
        Assert.Equal(("Sam Lee", false), (inbox.Single().With.Name, inbox.Single().LastMessage.IsRead));
        await prof.Client.PostAsJsonAsync($"/api/messages/conversations/{student.User.Id}", new { text = "What part?" }, Json);
        var opened = await ReadAsync<List<MessageDto>>(await prof.Client.GetAsync($"/api/messages/conversations/{student.User.Id}"));
        Assert.Equal(["hi professor im confused", "What part?"], opened.Select(m => m.Text));
        Assert.True(opened[0].IsRead);

        // The student's copy of the reply is unread until opened; polling with "after" returns only new messages.
        var polled = await ReadAsync<List<MessageDto>>(await student.Client.GetAsync($"{url}?after={first.Id}"));
        Assert.Equal("What part?", Assert.Single(polled).Text);
        Assert.Empty(await ReadAsync<List<MessageDto>>(await student.Client.GetAsync($"{url}?after={polled[0].Id}")));

        // Rules: same role, no shared course, empty and oversized text.
        Assert.Equal(HttpStatusCode.Forbidden, (await student.Client.PostAsJsonAsync($"/api/messages/conversations/{classmate.User.Id}", new { text = "hi" }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.Client.PostAsJsonAsync($"/api/messages/conversations/{outsider.User.Id}", new { text = "hi" }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await student.Client.PostAsJsonAsync(url, new { text = "   " }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await student.Client.PostAsJsonAsync(url, new { text = new string('x', 2501) }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await student.Client.GetAsync("/api/messages/conversations/9999")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CreateAnonymousClient().GetAsync("/api/messages/conversations")).StatusCode);

        // Another user's conversation with the same people stays private.
        Assert.Empty(await ReadAsync<List<MessageDto>>(await classmate.Client.GetAsync(url)));

        await using var db = NewContext();
        Assert.Equal(2, await db.Messages.CountAsync());
        Assert.All(await db.Messages.ToListAsync(), m => Assert.Equal(DateTimeKind.Utc, m.SentAt.Kind));
    }
}
