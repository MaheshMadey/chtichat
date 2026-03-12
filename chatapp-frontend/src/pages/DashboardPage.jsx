import { useState, useEffect, useRef, useCallback } from 'react';
import { useAuth } from '../context/AuthContext';
import { useNavigate } from 'react-router-dom';
import api from '../services/api';
import chatService from '../services/chatService';
import {
  MessageCircle,
  LogOut,
  Search,
  Send,
  Users,
  Wifi,
  WifiOff,
  Check,
  CheckCheck,
} from 'lucide-react';
import '../styles/dashboard.css';

export default function DashboardPage() {
  const { user, token, logout } = useAuth();
  const navigate = useNavigate();

  // State
  const [users, setUsers] = useState([]);
  const [selectedUser, setSelectedUser] = useState(null);
  const [messages, setMessages] = useState([]);
  const [messageText, setMessageText] = useState('');
  const [onlineUsers, setOnlineUsers] = useState(new Set());
  const [connected, setConnected] = useState(false);
  const [searchTerm, setSearchTerm] = useState('');
  const [loadingMessages, setLoadingMessages] = useState(false);

  const messagesEndRef = useRef(null);
  const chatContainerRef = useRef(null);
  const inputRef = useRef(null);

  // Scroll to bottom of messages
  const scrollToBottom = useCallback(() => {
    setTimeout(() => {
      messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
    }, 50);
  }, []);

  // Initialize SignalR connection
  useEffect(() => {
    if (!token) return;

    const initConnection = async () => {
      try {
        // Set up event handlers BEFORE connecting
        chatService.onReceiveMessage = (message) => {
          setMessages((prev) => {
            if (prev.some((m) => m.id === message.id)) return prev;
            return [...prev, message];
          });
          scrollToBottom();
        };

        chatService.onMessageSent = (message) => {
          setMessages((prev) => {
            if (prev.some((m) => m.id === message.id)) return prev;
            return [...prev, message];
          });
          scrollToBottom();
        };

        chatService.onUserOnline = (userId) => {
          setOnlineUsers((prev) => new Set([...prev, userId]));
        };

        chatService.onUserOffline = (userId) => {
          setOnlineUsers((prev) => {
            const next = new Set(prev);
            next.delete(userId);
            return next;
          });
        };

        chatService.onOnlineUsers = (userIds) => {
          setOnlineUsers(new Set(userIds));
        };

        chatService.onMessagesRead = (data) => {
          setMessages((prev) =>
            prev.map((m) =>
              data.messageIds.includes(m.id)
                ? { ...m, readAt: data.readAt }
                : m
            )
          );
        };

        await chatService.start(token);
        setConnected(true);
      } catch (err) {
        console.error('SignalR connection failed:', err);
        setConnected(false);
      }
    };

    initConnection();

    return () => {
      chatService.stop();
      setConnected(false);
    };
  }, [token, scrollToBottom]);

  // Fetch users list
  useEffect(() => {
    const fetchUsers = async () => {
      try {
        const response = await api.get('/users');
        setUsers(response.data);
      } catch (err) {
        console.error('Failed to fetch users:', err);
      }
    };

    fetchUsers();
  }, []);

  // Load conversation when selecting a user
  useEffect(() => {
    if (!selectedUser) return;

    const loadConversation = async () => {
      setLoadingMessages(true);
      try {
        const response = await api.get(
          `/messages/conversation/${selectedUser.id}`
        );
        setMessages(response.data);
        scrollToBottom();

        // Mark messages as read
        chatService.markMessagesAsRead(selectedUser.id);
      } catch (err) {
        console.error('Failed to load conversation:', err);
      } finally {
        setLoadingMessages(false);
      }
    };

    loadConversation();
  }, [selectedUser, scrollToBottom]);

  // Focus input when selecting a user
  useEffect(() => {
    if (selectedUser) {
      inputRef.current?.focus();
    }
  }, [selectedUser]);

  // Send message
  const handleSend = async (e) => {
    e.preventDefault();
    if (!messageText.trim() || !selectedUser || !connected) return;

    const text = messageText.trim();
    setMessageText('');

    try {
      await chatService.sendMessage(selectedUser.id, text);
    } catch (err) {
      console.error('Failed to send message:', err);
      setMessageText(text);
    }
  };

  // Handle logout
  const handleLogout = () => {
    chatService.stop();
    logout();
    navigate('/login');
  };

  // Filter users by search
  const filteredUsers = users.filter((u) =>
    u.username.toLowerCase().includes(searchTerm.toLowerCase())
  );

  // Format timestamp
  const formatTime = (dateStr) => {
    if (!dateStr) return '';
    const date = new Date(dateStr);
    return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  };

  const initials = user?.username
    ? user.username.slice(0, 2).toUpperCase()
    : '??';

  return (
    <div className="dashboard">
      {/* Top Nav */}
      <nav className="dashboard-nav">
        <div className="nav-brand">
          <div className="nav-brand-icon">
            <MessageCircle size={20} />
          </div>
          <h1>ChatApp</h1>
          <div className={`connection-status ${connected ? 'online' : 'offline'}`}>
            {connected ? <Wifi size={14} /> : <WifiOff size={14} />}
            <span>{connected ? 'Connected' : 'Disconnected'}</span>
          </div>
        </div>

        <div className="nav-user">
          <div className="nav-user-info">
            <div className="nav-user-name">{user?.username}</div>
            <div className="nav-user-email">{user?.email}</div>
          </div>
          <div className="nav-avatar">{initials}</div>
          <button className="logout-btn" onClick={handleLogout}>
            <LogOut size={16} />
            Logout
          </button>
        </div>
      </nav>

      {/* Main Content */}
      <div className="dashboard-content">
        {/* Sidebar — Contacts List */}
        <aside className="sidebar">
          <div className="sidebar-header">
            <h2>
              <Users size={16} />
              Contacts
              <span className="contact-count">{users.length}</span>
            </h2>
            <div className="search-box">
              <Search size={16} />
              <input
                type="text"
                placeholder="Search contacts..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
              />
            </div>
          </div>

          <div className="conversations-list">
            {filteredUsers.length === 0 ? (
              <div className="empty-conversations">
                <Users size={36} />
                <h3>No contacts found</h3>
                <p>Register another account to start chatting!</p>
              </div>
            ) : (
              filteredUsers.map((u) => (
                <div
                  key={u.id}
                  className={`contact-item ${
                    selectedUser?.id === u.id ? 'active' : ''
                  }`}
                  onClick={() => setSelectedUser(u)}
                >
                  <div className="contact-avatar">
                    {u.username.slice(0, 2).toUpperCase()}
                    <span
                      className={`status-dot ${
                        onlineUsers.has(u.id) ? 'online' : 'offline'
                      }`}
                    />
                  </div>
                  <div className="contact-info">
                    <div className="contact-name">{u.username}</div>
                    <div className="contact-status">
                      {onlineUsers.has(u.id) ? (
                        <span className="status-online">Online</span>
                      ) : (
                        <span className="status-offline-text">Offline</span>
                      )}
                    </div>
                  </div>
                </div>
              ))
            )}
          </div>
        </aside>

        {/* Chat Area */}
        <main className="chat-area">
          {!selectedUser ? (
            <div className="chat-placeholder">
              <div className="chat-placeholder-icon">
                <MessageCircle size={32} color="var(--accent-blue)" />
              </div>
              <h2>Welcome, {user?.username}! 💬</h2>
              <p>Select a contact from the sidebar to start chatting in real-time.</p>
            </div>
          ) : (
            <>
              {/* Chat header */}
              <div className="chat-header">
                <div className="chat-header-user">
                  <div className="contact-avatar small">
                    {selectedUser.username.slice(0, 2).toUpperCase()}
                    <span
                      className={`status-dot ${
                        onlineUsers.has(selectedUser.id) ? 'online' : 'offline'
                      }`}
                    />
                  </div>
                  <div>
                    <div className="chat-header-name">
                      {selectedUser.username}
                    </div>
                    <div className="chat-header-status">
                      {onlineUsers.has(selectedUser.id) ? (
                        <span className="status-online">Online</span>
                      ) : (
                        <span className="status-offline-text">Offline</span>
                      )}
                    </div>
                  </div>
                </div>
              </div>

              {/* Messages */}
              <div className="messages-container" ref={chatContainerRef}>
                {loadingMessages ? (
                  <div className="messages-loading">Loading messages...</div>
                ) : messages.length === 0 ? (
                  <div className="messages-empty">
                    <MessageCircle size={28} />
                    <p>No messages yet. Say hello! 👋</p>
                  </div>
                ) : (
                  messages.map((msg) => {
                    const isMine = msg.senderId === user?.id;
                    return (
                      <div
                        key={msg.id}
                        className={`message-bubble ${isMine ? 'sent' : 'received'}`}
                      >
                        <div className="message-content">{msg.content}</div>
                        <div className="message-meta">
                          <span className="message-time">
                            {formatTime(msg.sentAt)}
                          </span>
                          {isMine && (
                            <span className="message-status">
                              {msg.readAt ? (
                                <CheckCheck size={14} className="read" />
                              ) : (
                                <Check size={14} />
                              )}
                            </span>
                          )}
                        </div>
                      </div>
                    );
                  })
                )}
                <div ref={messagesEndRef} />
              </div>

              {/* Message input */}
              <form className="message-input-bar" onSubmit={handleSend}>
                <input
                  ref={inputRef}
                  type="text"
                  placeholder={
                    connected
                      ? `Message ${selectedUser.username}...`
                      : 'Reconnecting...'
                  }
                  value={messageText}
                  onChange={(e) => setMessageText(e.target.value)}
                  disabled={!connected}
                  maxLength={4000}
                />
                <button
                  type="submit"
                  disabled={!messageText.trim() || !connected}
                  className="send-btn"
                >
                  <Send size={18} />
                </button>
              </form>
            </>
          )}
        </main>
      </div>
    </div>
  );
}
