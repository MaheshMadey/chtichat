# 🚀 ChatApp - Deployment Quick Start

## Choose Your Deployment Method

### 1️⃣ Railway + Vercel (Easiest - 15 mins)
**Best for:** Learning, demos, small projects  
**Cost:** Free tier available

```bash
# See DEPLOYMENT.md for detailed steps
```

### 2️⃣ Docker Compose (Local/VPS - 5 mins)
**Best for:** Full control, any VPS provider

```powershell
# 1. Edit secrets
copy .env.production.example .env.docker
# Edit .env.docker with your passwords

# 2. Run deployment script
.\deploy-docker.ps1

# Your app will be at:
# http://localhost:5000 (API)
# http://localhost:3000 (Frontend)
```

### 3️⃣ Azure (Enterprise - 30 mins)
**Best for:** Production, scalability  
**Cost:** ~$50-100/month

See `DEPLOYMENT.md` Section 2 for Azure deployment.

---

## Pre-Deployment Checklist

- [ ] Change `Jwt__Secret` to a strong random string (64+ characters)
- [ ] Update database password
- [ ] Configure CORS origins with your frontend URL
- [ ] Test locally first: `dotnet run` and `npm run dev`
- [ ] Create a GitHub repository (needed for Railway/Vercel)

---

## Production URLs Structure

After deployment, you'll have:
- **Backend API:** `https://your-app.railway.app`
- **Frontend:** `https://your-app.vercel.app`
- **Database:** Managed by Railway/Azure (not publicly accessible)

---

## Quick Commands

### Test Production Build Locally
```bash
# Backend
cd ChatApp.API
dotnet publish -c Release
cd bin/Release/net9.0/publish
dotnet ChatApp.API.dll

# Frontend
cd chatapp-frontend
npm run build
npx serve -s dist
```

### Docker Commands
```bash
# Start
docker-compose up -d

# View logs
docker-compose logs -f api

# Stop
docker-compose down

# Rebuild after code changes
docker-compose up -d --build
```

### Database Migrations
```bash
# Add new migration
dotnet ef migrations add MigrationName --project ChatApp.Infrastructure --startup-project ChatApp.API

# Apply migrations
dotnet ef database update --project ChatApp.Infrastructure --startup-project ChatApp.API
```

---

## Environment Variables Reference

### Required
- `ConnectionStrings__DefaultConnection` - PostgreSQL connection
- `Jwt__Secret` - 64+ character random string
- `VITE_API_URL` - Backend URL (frontend only)

### Optional
- `Jwt__ExpirationInMinutes` - Token lifetime (default: 60)
- `ASPNETCORE_ENVIRONMENT` - Development/Production
- `AllowedOrigins` - CORS domains

---

## Troubleshooting

### "Cannot connect to database"
1. Check PostgreSQL is running
2. Verify connection string
3. Ensure migrations were applied: `dotnet ef database update`

### "CORS error in browser"
1. Add your frontend URL to CORS policy in `Program.cs`
2. Redeploy backend
3. Clear browser cache

### "SignalR disconnects immediately"
1. Verify JWT token is valid
2. Check WebSocket support on hosting platform
3. Ensure CORS includes `AllowCredentials()`

---

## Next Steps After Deployment

1. **Custom Domain:** Configure DNS and SSL
2. **Monitoring:** Set up logging and error tracking
3. **CI/CD:** Automate deployments with GitHub Actions
4. **Scaling:** Add Redis backplane for SignalR (multiple servers)
5. **Security:** Implement rate limiting and API versioning

---

## Support

- Full guide: `DEPLOYMENT.md`
- Docker setup: `docker-compose.yml`
- Environment examples: `.env.production.example`

**Estimated deployment time:**
- Railway + Vercel: 15 minutes
- Docker: 5 minutes
- Azure: 30 minutes
