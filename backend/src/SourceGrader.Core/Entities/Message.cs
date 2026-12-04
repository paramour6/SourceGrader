namespace SourceGrader.Core.Entities;

/// <summary>
/// A plain-text message from one user to another.
/// </summary>
public class Message
{
    /// <summary>
    /// The ID of the message.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The ID of the user who sent the message.
    /// </summary>
    public int SenderId { get; set; }
    /// <summary>
    /// The user who sent the message.
    /// </summary>
    public User Sender { get; set; } = null!;

    /// <summary>
    /// The ID of the user the message was sent to.
    /// </summary>
    public int RecipientId { get; set; }
    /// <summary>
    /// The user the message was sent to.
    /// </summary>
    public User Recipient { get; set; } = null!;

    /// <summary>
    /// The UTC date the message was sent.
    /// </summary>
    public DateTime SentAt { get; set; }

    /// <summary>
    /// Whether the recipient has opened the conversation since the message was sent.
    /// </summary>
    public bool IsRead { get; set; }

    /// <summary>
    /// The message text.
    /// </summary>
    public string Text { get; set; } = string.Empty;
}
