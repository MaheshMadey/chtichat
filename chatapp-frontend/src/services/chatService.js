import * as signalR from '@microsoft/signalr';

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5243/api';
const HUB_URL = API_BASE_URL.replace('/api', '/chathub');

class ChatService {
  constructor() {
    this.connection = null;
    this.onReceiveMessage = null;
    this.onMessageSent = null;
    this.onUserOnline = null;
    this.onUserOffline = null;
    this.onOnlineUsers = null;
    this.onMessagesRead = null;
  }

  /**
   * Start the SignalR connection with JWT token.
   * 
   * HOW IT WORKS:
   * - WebSockets can't send custom HTTP headers
   * - So we pass the JWT via query string: ?access_token=xxx
   * - The server extracts it in JwtBearerEvents.OnMessageReceived
   * - withAutomaticReconnect handles dropped connections gracefully
   */
  async start(token) {
    if (this.connection) {
      await this.stop();
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(HUB_URL, {
        accessTokenFactory: () => token,
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000]) // Retry delays in ms
      .configureLogging(signalR.LogLevel.Information)
      .build();

    // Register event handlers before starting
    this.connection.on('ReceiveMessage', (message) => {
      this.onReceiveMessage?.(message);
    });

    this.connection.on('MessageSent', (message) => {
      this.onMessageSent?.(message);
    });

    this.connection.on('UserOnline', (userId) => {
      this.onUserOnline?.(userId);
    });

    this.connection.on('UserOffline', (userId) => {
      this.onUserOffline?.(userId);
    });

    this.connection.on('OnlineUsers', (userIds) => {
      this.onOnlineUsers?.(userIds);
    });

    this.connection.on('MessagesRead', (data) => {
      this.onMessagesRead?.(data);
    });

    this.connection.onclose((error) => {
      console.log('SignalR connection closed', error);
    });

    this.connection.onreconnecting((error) => {
      console.log('SignalR reconnecting...', error);
    });

    this.connection.onreconnected((connectionId) => {
      console.log('SignalR reconnected with ID:', connectionId);
    });

    await this.connection.start();
    console.log('SignalR connected!');
  }

  /**
   * Send a message through the hub.
   * The server persists to DB then pushes to receiver.
   */
  async sendMessage(receiverId, content) {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke('SendMessage', {
        receiverId,
        content,
      });
    }
  }

  /**
   * Mark messages as read (triggers blue ticks for the sender).
   */
  async markMessagesAsRead(otherUserId) {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke('MarkMessagesAsRead', otherUserId);
    }
  }

  async stop() {
    if (this.connection) {
      await this.connection.stop();
      this.connection = null;
    }
  }

  get isConnected() {
    return this.connection?.state === signalR.HubConnectionState.Connected;
  }
}

// Singleton instance — one connection per app
const chatService = new ChatService();
export default chatService;
