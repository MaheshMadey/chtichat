using ChatApp.Domain.Entities;

namespace ChatApp.Domain.Interfaces;

public interface IMessageRepository
{
    Task AddAsync(Message message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get conversation history between two users, ordered by most recent first.
    /// Uses cursor-based pagination (before a certain timestamp) — more scalable than OFFSET.
    /// 
    /// WHY CURSOR PAGINATION?
    /// - OFFSET pagination: "Skip 1000 rows" → DB still scans all 1000. Slow at scale.
    /// - Cursor pagination: "Get messages before this timestamp" → uses index. O(log n).
    /// - WhatsApp/Slack both use cursor-based pagination for chat history.
    /// </summary>
    Task<List<Message>> GetConversationAsync(
        Guid userId1,
        Guid userId2,
        int pageSize = 50,
        DateTime? before = null,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
