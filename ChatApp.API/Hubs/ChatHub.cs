using System.Collections.Concurrent;
using System.Security.Claims;
using ChatApp.Application.DTOs;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChatApp.API.Hubs;

/// <summary>
/// The real-time messaging hub — the beating heart of the chat system.
/// 
/// HOW SIGNALR WORKS (interview gold):
/// ─────────────────────────────────────
/// 1. Client opens a WebSocket connection to /chathub (with JWT in query string)
/// 2. Server maps ConnectionId → UserId in a concurrent dictionary
/// 3. When User A sends a message to User B:
///    a. Server validates the JWT, persists message to DB
///    b. Server looks up User B's ConnectionId(s)
///    c. Server pushes the message to User B in real-time via WebSocket
///    d. If User B is offline, message is still in DB — they'll see it when they reconnect
/// 
/// WHY [Authorize]?
/// - Every hub method automatically has access to Context.User (the JWT claims)
/// - No unauthenticated user can connect — the handshake fails before OnConnectedAsync
/// 
/// AT FAANG SCALE:
/// - The ConcurrentDictionary approach works for a single server
/// - For multiple servers, you'd use Redis backplane (AddStackExchangeRedis)
///   so all servers share the connection map
/// - SignalR groups could also be used for group chats (Phase 3)
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    // Thread-safe mapping: UserId → Set of ConnectionIds
    // WHY a set? A user can have multiple tabs/devices open simultaneously.
    // ConcurrentDictionary is lock-free for reads — critical at scale.
    private static readonly ConcurrentDictionary<string, HashSet<string>> _userConnections = new();

    private readonly IMessageRepository _messageRepository;
    private readonly IUserRepository _userRepository;

    public ChatHub(IMessageRepository messageRepository, IUserRepository userRepository)
    {
        _messageRepository = messageRepository;
        _userRepository = userRepository;
    }

    /// <summary>
    /// Called automatically when a client connects.
    /// Maps the user's ConnectionId to their UserId for message routing.
    /// Also notifies all other connected users that this user is now online.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();

        _userConnections.AddOrUpdate(
            userId,
            // Factory: first connection for this user
            _ => new HashSet<string> { Context.ConnectionId },
            // Update: user already has connections, add this one
            (_, connections) =>
            {
                lock (connections)
                {
                    connections.Add(Context.ConnectionId);
                }
                return connections;
            });

        // Broadcast online status to all connected clients
        await Clients.Others.SendAsync("UserOnline", userId);

        // Send the current online users list to the newly connected client
        var onlineUserIds = _userConnections.Keys.ToList();
        await Clients.Caller.SendAsync("OnlineUsers", onlineUserIds);

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Called automatically when a client disconnects.
    /// Removes the ConnectionId and notifies others if the user has no more connections.
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetUserId();

        if (_userConnections.TryGetValue(userId, out var connections))
        {
            lock (connections)
            {
                connections.Remove(Context.ConnectionId);
            }

            // Only broadcast offline if user has NO remaining connections
            // (they might still have another tab open)
            if (connections.Count == 0)
            {
                _userConnections.TryRemove(userId, out _);
                await Clients.Others.SendAsync("UserOffline", userId);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Client invokes this to send a message.
    /// 
    /// FLOW:
    /// 1. Validate sender identity from JWT (cannot be spoofed)
    /// 2. Create Message entity (domain layer validates content)
    /// 3. Persist to database
    /// 4. Push to receiver in real-time (if online)
    /// 5. Return confirmation to sender
    /// 
    /// WHY PERSIST FIRST, THEN PUSH?
    /// - If we push first and DB fails, the receiver sees a ghost message
    /// - Persist-first guarantees data consistency (database is source of truth)
    /// - This is the pattern WhatsApp/Slack use
    /// </summary>
    public async Task SendMessage(SendMessageRequest request)
    {
        var senderId = Guid.Parse(GetUserId());

        // Create domain entity — all validation happens here
        var message = Message.Create(senderId, request.ReceiverId, request.Content);

        // Persist to database (source of truth)
        await _messageRepository.AddAsync(message);
        await _messageRepository.SaveChangesAsync();

        // Build the response DTO
        var sender = await _userRepository.GetByIdAsync(senderId);
        var receiver = await _userRepository.GetByIdAsync(request.ReceiverId);

        var response = new MessageResponse
        {
            Id = message.Id,
            SenderId = message.SenderId,
            SenderUsername = sender?.Username ?? "Unknown",
            ReceiverId = message.ReceiverId,
            ReceiverUsername = receiver?.Username ?? "Unknown",
            Content = message.Content,
            SentAt = message.SentAt
        };

        // Push to receiver if they're online
        if (_userConnections.TryGetValue(request.ReceiverId.ToString(), out var receiverConnections))
        {
            List<string> connectionsCopy;
            lock (receiverConnections)
            {
                connectionsCopy = receiverConnections.ToList();
            }
            await Clients.Clients(connectionsCopy).SendAsync("ReceiveMessage", response);
        }

        // Confirm to sender (all their devices/tabs)
        if (_userConnections.TryGetValue(senderId.ToString(), out var senderConnections))
        {
            List<string> connectionsCopy;
            lock (senderConnections)
            {
                connectionsCopy = senderConnections.ToList();
            }
            await Clients.Clients(connectionsCopy).SendAsync("MessageSent", response);
        }
    }

    /// <summary>
    /// Client invokes this to mark messages as read.
    /// Updates DB and notifies the original sender (for read receipts / blue ticks).
    /// </summary>
    public async Task MarkMessagesAsRead(Guid otherUserId)
    {
        var userId = Guid.Parse(GetUserId());

        // Get unread messages from otherUser to this user
        var messages = await _messageRepository.GetConversationAsync(userId, otherUserId, pageSize: 200);
        var unread = messages.Where(m => m.ReceiverId == userId && m.ReadAt is null).ToList();

        foreach (var msg in unread)
        {
            msg.MarkAsRead();
        }

        if (unread.Count > 0)
        {
            await _messageRepository.SaveChangesAsync();

            // Notify the other user that their messages were read (blue ticks!)
            if (_userConnections.TryGetValue(otherUserId.ToString(), out var connections))
            {
                List<string> connectionsCopy;
                lock (connections)
                {
                    connectionsCopy = connections.ToList();
                }
                await Clients.Clients(connectionsCopy).SendAsync("MessagesRead", new
                {
                    ReadBy = userId,
                    MessageIds = unread.Select(m => m.Id).ToList(),
                    ReadAt = DateTime.UtcNow
                });
            }
        }
    }

    /// <summary>
    /// Extracts the UserId from the JWT claims.
    /// The [Authorize] attribute guarantees this exists.
    /// </summary>
    private string GetUserId()
    {
        return Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? Context.User?.FindFirst("sub")?.Value
            ?? throw new HubException("User ID not found in token.");
    }
}
