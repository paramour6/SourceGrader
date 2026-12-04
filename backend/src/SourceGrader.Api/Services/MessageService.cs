using SourceGrader.Api.Services.Exceptions;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Api.Services;

/// <summary>
/// Sends and reads messages between students and instructors who share a course.
/// </summary>
public class MessageService(IUnitOfWork unitOfWork, TimeProvider timeProvider) : IMessageService
{
    private const int PageSize = 200;

    /// <summary>
    /// Gets the latest message of each of the user's conversations, newest first.
    /// </summary>
    public async Task<IReadOnlyList<Message>> GetConversationsAsync(int userId, CancellationToken cancellationToken = default)
        => await unitOfWork.Messages.GetLatestPerConversationAsync(userId, cancellationToken);

    /// <summary>
    /// Gets the people the user may start a conversation with (shared course, opposite role).
    /// </summary>
    public async Task<IReadOnlyList<User>> GetContactsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await unitOfWork.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User {userId} was not found.");
        return await unitOfWork.Courses.GetContactsAsync(userId, user.Role, cancellationToken);
    }

    /// <summary>
    /// Gets the messages exchanged with another user (only newer than afterId when given) and marks the
    /// ones received as read.
    /// </summary>
    public async Task<IReadOnlyList<Message>> GetMessagesAsync(int userId, int otherUserId, int? afterId, CancellationToken cancellationToken = default)
    {
        if (!await unitOfWork.Users.ExistsAsync(otherUserId, cancellationToken))
        {
            throw new NotFoundException($"User {otherUserId} was not found.");
        }

        var messages = await unitOfWork.Messages.GetConversationAsync(userId, otherUserId, afterId, PageSize, cancellationToken);

        var unread = await unitOfWork.Messages.GetUnreadAsync(userId, otherUserId, cancellationToken);
        if (unread.Count > 0)
        {
            foreach (var message in unread)
            {
                message.IsRead = true;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            // The returned copies were loaded before they were marked.
            foreach (var message in messages.Where(m => m.RecipientId == userId))
            {
                message.IsRead = true;
            }
        }

        return messages;
    }

    /// <summary>
    /// Sends a message. A student and an instructor may only message each other while they share a course.
    /// </summary>
    public async Task<Message> SendAsync(int senderId, int recipientId, string text, CancellationToken cancellationToken = default)
    {
        var body = text?.Trim() ?? string.Empty;
        if (body.Length == 0)
        {
            throw new InvalidRequestException("A message cannot be empty.");
        }

        if (body.Length > IMessageService.MaxLength)
        {
            throw new InvalidRequestException($"A message can be at most {IMessageService.MaxLength} characters.");
        }

        if (senderId == recipientId)
        {
            throw new InvalidRequestException("You cannot message yourself.");
        }

        var sender = await unitOfWork.Users.GetByIdAsync(senderId, cancellationToken)
            ?? throw new NotFoundException($"User {senderId} was not found.");
        var recipient = await unitOfWork.Users.GetByIdAsync(recipientId, cancellationToken)
            ?? throw new NotFoundException($"User {recipientId} was not found.");

        if (sender.Role == recipient.Role)
        {
            throw new ForbiddenException("Students and instructors can only message each other.");
        }

        var (studentId, instructorId) = sender.Role == UserRole.Student ? (senderId, recipientId) : (recipientId, senderId);
        if (!await unitOfWork.Courses.ShareCourseAsync(studentId, instructorId, cancellationToken))
        {
            throw new ForbiddenException("You can only message people you share a course with.");
        }

        var message = new Message
        {
            SenderId = senderId,
            RecipientId = recipientId,
            Sender = sender,
            Recipient = recipient,
            SentAt = timeProvider.GetUtcNow().UtcDateTime,
            Text = body,
        };
        unitOfWork.Messages.Add(message);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return message;
    }
}
