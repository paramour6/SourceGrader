using System.ComponentModel.DataAnnotations;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Dtos;

/// <summary>
/// A message with its sender, recipient, send date, read status, and text.
/// </summary>
public record MessageDto(int Id, int SenderId, string SenderName, int RecipientId, string RecipientName, DateTime SentAt, bool IsRead, string Text);

/// <summary>
/// A person the caller may message.
/// </summary>
public record ContactDto(int Id, string Name, UserRole Role);

/// <summary>
/// A conversation with another user and its latest message.
/// </summary>
public record ConversationDto(ContactDto With, MessageDto LastMessage);

/// <summary>
/// Request body for sending a message.
/// </summary>
public class SendMessageRequest
{
    /// <summary>
    /// The message text.
    /// </summary>
    [Required] public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Maps messages and users for the messaging endpoints.
/// </summary>
public static class MessageMapper
{
    private static string NameOf(User user) => $"{user.FirstName} {user.LastName}".Trim();

    /// <summary>
    /// Maps a message loaded with its sender and recipient.
    /// </summary>
    public static MessageDto ToDto(this Message m)
        => new(m.Id, m.SenderId, NameOf(m.Sender), m.RecipientId, NameOf(m.Recipient), m.SentAt, m.IsRead, m.Text);

    /// <summary>
    /// Maps a user to a contact.
    /// </summary>
    public static ContactDto ToContact(this User user) => new(user.Id, NameOf(user), user.Role);

    /// <summary>
    /// Maps the latest message of a conversation, seen from the user's side.
    /// </summary>
    public static ConversationDto ToConversation(this Message last, int userId)
        => new((last.SenderId == userId ? last.Recipient : last.Sender).ToContact(), last.ToDto());
}
