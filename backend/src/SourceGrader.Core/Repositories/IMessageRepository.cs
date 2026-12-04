using SourceGrader.Core.Entities;

namespace SourceGrader.Core.Repositories;

/// <summary>
/// Data access for messages between two users.
/// </summary>
public interface IMessageRepository : IRepository<Message>
{
    /// <summary>
    /// Gets the latest message of every conversation the user is part of, newest first, with both users loaded.
    /// </summary>
    Task<IReadOnlyList<Message>> GetLatestPerConversationAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the messages between two users in sending order. With afterId only newer messages are returned,
    /// otherwise the most recent ones (at most limit).
    /// </summary>
    Task<IReadOnlyList<Message>> GetConversationAsync(int userId, int otherUserId, int? afterId, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the tracked messages sent by senderId to recipientId that are not read yet.
    /// </summary>
    Task<IReadOnlyList<Message>> GetUnreadAsync(int recipientId, int senderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the user has sent or received any message.
    /// </summary>
    Task<bool> AnyForUserAsync(int userId, CancellationToken cancellationToken = default);
}
