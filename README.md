# ChatApp - Real-Time Messaging System

A production-ready chat application built with **ASP.NET Core 9.0**, **React**, **SignalR**, and **PostgreSQL**.

## 🚀 Features

- ✅ **JWT Authentication** - Secure user registration and login
- ✅ **Real-Time Messaging** - WebSocket-based chat with SignalR
- ✅ **Online Status** - Live user presence tracking
- ✅ **Read Receipts** - Blue ticks like WhatsApp
- ✅ **Message History** - Cursor-based pagination
- ✅ **Clean Architecture** - Separation of concerns (Domain, Application, Infrastructure, API)
- ✅ **Dark Theme UI** - Modern Catppuccin Mocha design
- ✅ **PostgreSQL Database** - Production-grade data persistence

## 🏗️ Architecture

```
ChatApp.Domain         → Core entities (User, Message)
ChatApp.Application    → Business logic, DTOs, interfaces
ChatApp.Infrastructure → EF Core, repositories, JWT, SignalR hub
ChatApp.API            → REST controllers, SignalR endpoints
chatapp-frontend       → React + Vite + SignalR client
```

## 🛠️ Technology Stack

### Backend
- ASP.NET Core 9.0 Web API
- Entity Framework Core 9.0
- PostgreSQL 17
- SignalR for real-time communication
- BCrypt for password hashing
- JWT Bearer authentication

### Frontend
- React 18 + Vite
- SignalR JavaScript client
- Axios for HTTP requests
- React Router for navigation
- React Hot Toast for notifications

## 📦 Quick Start (Development)

### Prerequisites
- .NET 9.0 SDK
- Node.js 20+
- PostgreSQL 17
- Git

### 1. Clone and Setup Database
```bash
git clone <your-repo>
cd ChatApp

# Create PostgreSQL database
psql -U postgres
CREATE DATABASE chatapp;
\q

# Apply migrations
cd ChatApp.API
dotnet ef database update --project ../ChatApp.Infrastructure
```

### 2. Run Backend
```bash
cd ChatApp.API
dotnet run
# API runs at http://localhost:5243
```

### 3. Run Frontend
```bash
cd chatapp-frontend
npm install
npm run dev
# Frontend runs at http://localhost:5173
```

### 4. Test
- Register two users
- Open two browser tabs (or incognito)
- Login as different users and start chatting!

## 🚀 Deployment

See detailed deployment guides:
- **[Quick Start (Railway + Vercel)](DEPLOYMENT_QUICKSTART.md)** - 15 minutes, free tier
- **[Full Guide (Azure, Docker, VPS)](DEPLOYMENT.md)** - All deployment options

### Quick Deploy with Docker
```powershell
# 1. Edit secrets
copy .env.production.example .env.docker

# 2. Deploy
.\deploy-docker.ps1

# App runs at:
# http://localhost:5000 (API)
# http://localhost:3000 (Frontend)
```

## 📝 Environment Variables

### Backend (.NET)
```env
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=chatapp;Username=postgres;Password=postgres
Jwt__Secret=YourSuperSecretKeyThatIsAtLeast64CharactersLong
Jwt__Issuer=ChatApp
Jwt__Audience=ChatAppUsers
```

### Frontend (React)
```env
VITE_API_URL=http://localhost:5243/api
```

## 🔐 Security Features

- Password hashing with BCrypt (work factor 12)
- JWT token authentication with HS256
- CORS protection
- SQL injection prevention (EF Core parameterized queries)
- Input validation on all endpoints
- Soft delete for messages (data retention)

## 📊 Database Schema

### Users Table
- Id (UUID)
- Username (unique)
- Email (unique)
- PasswordHash
- CreatedAt, LastLoginAt
- IsActive (soft delete)

### Messages Table
- Id (UUID)
- SenderId, ReceiverId (foreign keys)
- Content (max 4000 chars)
- SentAt, DeliveredAt, ReadAt
- IsDeleted (soft delete)
- Indexes on conversation pairs for performance

## 🧪 Testing

### Backend
```bash
cd ChatApp.API
dotnet test
```

### Frontend
```bash
cd chatapp-frontend
npm run test
```

### Manual Testing
```powershell
# Register user
Invoke-RestMethod -Uri "http://localhost:5243/api/auth/register" -Method Post -ContentType "application/json" -Body '{"username":"test","email":"test@example.com","password":"Password123!"}'

# Login
Invoke-RestMethod -Uri "http://localhost:5243/api/auth/login" -Method Post -ContentType "application/json" -Body '{"email":"test@example.com","password":"Password123!"}'
```

## 📁 Project Structure

```
ChatApp/
├── ChatApp.Domain/
│   ├── Entities/         # User, Message
│   └── Interfaces/       # Repository contracts
├── ChatApp.Application/
│   ├── DTOs/            # Request/Response models
│   ├── Interfaces/      # Service contracts
│   └── Services/        # AuthService
├── ChatApp.Infrastructure/
│   ├── Data/            # DbContext, Migrations, Configurations
│   ├── Repositories/    # EF Core implementations
│   └── Authentication/  # JWT generator
├── ChatApp.API/
│   ├── Controllers/     # AuthController, MessagesController, UsersController
│   ├── Hubs/           # ChatHub (SignalR)
│   └── Program.cs      # DI, middleware pipeline
└── chatapp-frontend/
    ├── src/
    │   ├── components/  # ProtectedRoute
    │   ├── context/     # AuthContext
    │   ├── pages/       # Login, Register, Dashboard
    │   ├── services/    # api.js, chatService.js
    │   └── styles/      # CSS modules
    └── public/
```

## 🎯 Future Enhancements

- [ ] Group chats
- [ ] File uploads (images, documents)
- [ ] Voice/video calls
- [ ] Message reactions (emoji)
- [ ] User blocking
- [ ] Message search
- [ ] Push notifications
- [ ] Redis backplane for SignalR (multi-server)
- [ ] Rate limiting
- [ ] Admin dashboard

## 📚 Learning Resources

This project demonstrates:
- Clean Architecture in .NET
- SOLID principles
- Repository pattern
- JWT authentication flow
- WebSocket real-time communication
- Entity Framework Core best practices
- React state management
- Production deployment patterns

## 🤝 Contributing

Contributions welcome! Please:
1. Fork the repository
2. Create a feature branch
3. Commit your changes
4. Push and create a Pull Request

## 📄 License

MIT License - feel free to use this for learning or commercial projects.

## 👤 Author

Built with ❤️ as a FAANG-level learning project

## 🐛 Troubleshooting

See [DEPLOYMENT.md](DEPLOYMENT.md#troubleshooting) for common issues and solutions.

---

**Star ⭐ this repo if you found it helpful!**
