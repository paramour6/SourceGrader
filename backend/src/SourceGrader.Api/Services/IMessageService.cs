using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Services;

/// <summary>
/// Business operations for messages between students and instructors.
/// </summary>
public interface IMessageService
{
    /// <summary>
    /// The longest allowed message text.
    /// </summary>
    const int MaxLength = 2500;

    /// <summary>
    /// Gets the latest message of each of the user's conversations, newest first.
    /// </summary>
    Task<IReadOnlyList<Message>> GetConversationsAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the people the user may start a conversation with (shared course, opposite role).
    /// </summary>
    Task<IReadOnlyList<User>> GetContactsAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the messages exchanged with another user (only newer than afterId when given) and marks the
    /// ones received as read.
    /// </summary>
    Task<IReadOnlyList<Message>> GetMessagesAsync(int userId, int otherUserId, int? afterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a message. A student and an instructor may only message each other while they share a course.
    /// </summary>
    Task<Message> SendAsync(int senderId, int recipientId, string text, CancellationToken cancellationToken = default);
}
