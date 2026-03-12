using System.Security.Claims;
using ChatApp.Application.DTOs;
using ChatApp.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatApp.API.Controllers;

/// <summary>
/// REST endpoints for message history.
/// 
/// WHY REST FOR HISTORY + SIGNALR FOR REAL-TIME?
/// - REST is perfect for request-response: "Give me the last 50 messages"
/// - SignalR is perfect for push: "Here's a new message that just arrived"
/// - This is exactly how Slack, Discord, and WhatsApp work.
///   The initial chat load = REST, ongoing messages = WebSocket.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly IMessageRepository _messageRepository;

    public MessagesController(IMessageRepository messageRepository)
    {
        _messageRepository = messageRepository;
    }

    /// <summary>
    /// GET /api/messages/conversation/{otherUserId}?before=2025-01-01T00:00:00Z&pageSize=50
    /// 
    /// Returns chat history between the authenticated user and otherUserId.
    /// Uses cursor-based pagination for scalability.
    /// </summary>
    [HttpGet("conversation/{otherUserId:guid}")]
    public async Task<ActionResult<List<MessageResponse>>> GetConversation(
        Guid otherUserId,
        [FromQuery] DateTime? before = null,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();

        if (pageSize is < 1 or > 100)
            pageSize = 50;

        var messages = await _messageRepository.GetConversationAsync(
            userId, otherUserId, pageSize, before, cancellationToken);

        var response = messages.Select(m => new MessageResponse
        {
            Id = m.Id,
            SenderId = m.SenderId,
            SenderUsername = m.Sender.Username,
            ReceiverId = m.ReceiverId,
            ReceiverUsername = m.Receiver.Username,
            Content = m.Content,
            SentAt = m.SentAt,
            DeliveredAt = m.DeliveredAt,
            ReadAt = m.ReadAt
        }).ToList();

        return Ok(response);
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        return Guid.Parse(userIdClaim!);
    }
}
