using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Auth;
using SourceGrader.Api.Dtos;
using SourceGrader.Api.Services;

namespace SourceGrader.Api.Controllers;

/// <summary>
/// Controller for messages between students and instructors.
/// </summary>
[ApiController]
[Authorize]
[Route("api/messages")]
public class MessageController(IMessageService messageService, ILogger<MessageController> logger) : ControllerBase
{
    /// <summary>
    /// Lists the caller's conversations with the latest message of each, newest first.
    /// </summary>
    [HttpGet("conversations")]
    public async Task<ActionResult<IReadOnlyList<ConversationDto>>> GetConversations(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var latest = await messageService.GetConversationsAsync(userId, cancellationToken);
        return latest.Select(m => m.ToConversation(userId)).ToList();
    }

    /// <summary>
    /// Lists the people the caller may start a conversation with.
    /// </summary>
    [HttpGet("contacts")]
    public async Task<ActionResult<IReadOnlyList<ContactDto>>> GetContacts(CancellationToken cancellationToken)
    {
        var contacts = await messageService.GetContactsAsync(User.GetUserId(), cancellationToken);
        return contacts.Select(u => u.ToContact()).ToList();
    }

    /// <summary>
    /// Gets the messages exchanged with a user (only newer than "after" when given) and marks received ones as read.
    /// </summary>
    [HttpGet("conversations/{userId:int}")]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> GetMessages(int userId, [FromQuery] int? after, CancellationToken cancellationToken)
    {
        var messages = await messageService.GetMessagesAsync(User.GetUserId(), userId, after, cancellationToken);
        return messages.Select(m => m.ToDto()).ToList();
    }

    /// <summary>
    /// Sends a message to a user.
    /// </summary>
    [HttpPost("conversations/{userId:int}")]
    public async Task<ActionResult<MessageDto>> Send(int userId, SendMessageRequest request, CancellationToken cancellationToken)
    {
        var senderId = User.GetUserId();
        var message = await messageService.SendAsync(senderId, userId, request.Text, cancellationToken);

        logger.LogInformation("User {SenderId} sent message {MessageId} to user {RecipientId}", senderId, message.Id, userId);
        return message.ToDto();
    }
}
