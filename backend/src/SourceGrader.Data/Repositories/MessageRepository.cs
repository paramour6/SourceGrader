using Microsoft.EntityFrameworkCore;
using SourceGrader.Core.Entities;
using SourceGrader.Core.Repositories;

namespace SourceGrader.Data.Repositories;

/// <summary>
/// EF Core implementation of the message repository.
/// </summary>
public class MessageRepository(SourceGraderDbContext context) : Repository<Message>(context), IMessageRepository
{
    /// <summary>
    /// Gets the latest message of every conversation the user is part of, newest first, with both users loaded.
    /// </summary>
    public async Task<IReadOnlyList<Message>> GetLatestPerConversationAsync(int userId, CancellationToken cancellationToken = default)
    {
        var latestIds = await Set
            .Where(m => m.SenderId == userId || m.RecipientId == userId)
            .GroupBy(m => m.SenderId == userId ? m.RecipientId : m.SenderId)
            .Select(g => g.Max(m => m.Id))
            .ToListAsync(cancellationToken);

        return await Set.AsNoTracking()
            .Include(m => m.Sender).Include(m => m.Recipient)
            .Where(m => latestIds.Contains(m.Id))
            .OrderByDescending(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Gets the messages between two users in sending order. With afterId only newer messages are returned,
    /// otherwise the most recent ones (at most limit).
    /// </summary>
    public async Task<IReadOnlyList<Message>> GetConversationAsync(int userId, int otherUserId, int? afterId, int limit, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking()
            .Include(m => m.Sender).Include(m => m.Recipient)
            .Where(m => (m.SenderId == userId && m.RecipientId == otherUserId) || (m.SenderId == otherUserId && m.RecipientId == userId));

        if (afterId is not null)
        {
            return await query.Where(m => m.Id > afterId).OrderBy(m => m.Id).Take(limit).ToListAsync(cancellationToken);
        }

        var latest = await query.OrderByDescending(m => m.Id).Take(limit).ToListAsync(cancellationToken);
        latest.Reverse();
        return latest;
    }

    /// <summary>
    /// Gets the tracked messages sent by senderId to recipientId that are not read yet.
    /// </summary>
    public async Task<IReadOnlyList<Message>> GetUnreadAsync(int recipientId, int senderId, CancellationToken cancellationToken = default)
        => await Set.Where(m => m.RecipientId == recipientId && m.SenderId == senderId && !m.IsRead).ToListAsync(cancellationToken);

    /// <summary>
    /// Whether the user has sent or received any message.
    /// </summary>
    public async Task<bool> AnyForUserAsync(int userId, CancellationToken cancellationToken = default)
        => await Set.AnyAsync(m => m.SenderId == userId || m.RecipientId == userId, cancellationToken);
}
