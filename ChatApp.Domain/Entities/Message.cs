namespace ChatApp.Domain.Entities;

/// <summary>
/// Represents a chat message between two users.
/// 
/// DESIGN DECISIONS:
/// 1. SenderId + ReceiverId: Direct messaging model (1-to-1).
///    Group messaging comes later (Phase 3+) with a Conversation/Room entity.
/// 2. SentAt vs DeliveredAt vs ReadAt: Three timestamps for message lifecycle.
///    WhatsApp's blue ticks = exactly this pattern.
///    - SentAt: When sender pressed send (set by server, NOT client — prevents cheating)
///    - DeliveredAt: When receiver's device received it
///    - ReadAt: When receiver actually opened/read it
/// 3. IsDeleted: Soft delete — "Delete for me" feature. The message stays in DB.
///    WhatsApp's "This message was deleted" = soft delete.
/// 4. Navigation properties (Sender, Receiver): EF Core uses these for JOINs.
///    They're NOT loaded by default (lazy loading is OFF) — you explicitly Include() them.
/// </summary>
public class Message
{
    private Message() { }

    public Guid Id { get; private set; }
    public Guid SenderId { get; private set; }
    public Guid ReceiverId { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public DateTime SentAt { get; private set; }
    public DateTime? DeliveredAt { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public bool IsDeleted { get; private set; }

    // Navigation properties — EF Core uses these for SQL JOINs
    public User Sender { get; private set; } = null!;
    public User Receiver { get; private set; } = null!;

    /// <summary>
    /// Factory method — the ONLY way to create a Message.
    /// Server sets SentAt = UtcNow. Client cannot fake timestamps.
    /// </summary>
    public static Message Create(Guid senderId, Guid receiverId, string content)
    {
        if (senderId == Guid.Empty)
            throw new ArgumentException("Sender ID is required.", nameof(senderId));

        if (receiverId == Guid.Empty)
            throw new ArgumentException("Receiver ID is required.", nameof(receiverId));

        if (senderId == receiverId)
            throw new ArgumentException("Cannot send a message to yourself.");

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Message content cannot be empty.", nameof(content));

        if (content.Length > 4000)
            throw new ArgumentException("Message content exceeds maximum length of 4000 characters.", nameof(content));

        return new Message
        {
            Id = Guid.NewGuid(),
            SenderId = senderId,
            ReceiverId = receiverId,
            Content = content.Trim(),
            SentAt = DateTime.UtcNow,
            IsDeleted = false
        };
    }

    public void MarkAsDelivered()
    {
        if (DeliveredAt is null)
            DeliveredAt = DateTime.UtcNow;
    }

    public void MarkAsRead()
    {
        if (ReadAt is null)
        {
            ReadAt = DateTime.UtcNow;
            // If marking as read, it's also delivered
            MarkAsDelivered();
        }
    }

    public void SoftDelete()
    {
        IsDeleted = true;
    }
}
