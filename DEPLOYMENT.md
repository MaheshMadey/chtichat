# ChatApp Deployment Guide

## Prerequisites
- GitHub account
- Railway.app account (sign up at railway.app)
- Vercel account (sign up at vercel.com)

## Part 1: Deploy Backend + Database to Railway

### Step 1: Prepare the code
1. Create a GitHub repository for your project
2. Push your code to GitHub

### Step 2: Deploy to Railway
1. Go to railway.app and click "New Project"
2. Choose "Deploy from GitHub repo"
3. Select your ChatApp repository
4. Railway will auto-detect .NET and deploy the API

### Step 3: Add PostgreSQL Database
1. In your Railway project, click "New" → "Database" → "Add PostgreSQL"
2. Railway will provision a PostgreSQL database
3. Get the connection string from the PostgreSQL service

### Step 4: Configure Environment Variables
In Railway, add these environment variables to your API service:

```
ConnectionStrings__DefaultConnection=<Railway PostgreSQL connection string>
Jwt__Secret=<generate a strong 64-character random string>
Jwt__Issuer=ChatApp
Jwt__Audience=ChatAppUsers
Jwt__ExpirationInMinutes=60
ASPNETCORE_ENVIRONMENT=Production
```

### Step 5: Apply Database Migrations
Railway will run migrations automatically if you add this to your .csproj:
```xml
<Target Name="ApplyMigrations" AfterTargets="Build">
  <Exec Command="dotnet ef database update" />
</Target>
```

OR manually via Railway CLI:
```bash
railway run dotnet ef database update --project ChatApp.Infrastructure --startup-project ChatApp.API
```

---

## Part 2: Deploy Frontend to Vercel

### Step 1: Update API URL
In `chatapp-frontend/src/services/api.js`, change:
```javascript
const API_BASE_URL = process.env.VITE_API_URL || 'http://localhost:5243/api';
```

In `chatapp-frontend/src/services/chatService.js`, change:
```javascript
const HUB_URL = process.env.VITE_API_URL?.replace('/api', '/chathub') || 'http://localhost:5243/chathub';
```

### Step 2: Deploy to Vercel
1. Push your frontend code to GitHub
2. Go to vercel.com → "New Project"
3. Import your GitHub repository
4. Configure:
   - **Framework Preset:** Vite
   - **Root Directory:** chatapp-frontend
   - **Build Command:** `npm run build`
   - **Output Directory:** `dist`

5. Add Environment Variable:
   - `VITE_API_URL` = `https://your-railway-app.railway.app/api`

6. Click "Deploy"

### Step 3: Update CORS in Backend
Update `ChatApp.API/Program.cs`:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(
            "http://localhost:5173",
            "https://your-vercel-app.vercel.app"  // Add your Vercel URL
        )
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});
```

Redeploy to Railway.

---

## Part 3: Production Checklist

### Security
- [ ] Change JWT secret to a strong random string
- [ ] Use HTTPS only (Railway/Vercel handle this automatically)
- [ ] Enable rate limiting (add middleware)
- [ ] Add input validation on all endpoints
- [ ] Never commit secrets to Git (use .env files)

### Performance
- [ ] Enable response compression
- [ ] Add Redis for SignalR backplane (if scaling to multiple servers)
- [ ] Configure database connection pooling
- [ ] Add CDN for static assets

### Monitoring
- [ ] Set up Application Insights (Azure) or Sentry
- [ ] Configure logging (Serilog to PostgreSQL or external service)
- [ ] Set up health check endpoints
- [ ] Configure alerts for errors

---

## Quick Commands

### Build for Production
```bash
# Backend
cd ChatApp.API
dotnet publish -c Release -o ./publish

# Frontend
cd chatapp-frontend
npm run build
```

### Test Production Build Locally
```bash
# Backend
cd ChatApp.API/publish
dotnet ChatApp.API.dll

# Frontend (using serve)
cd chatapp-frontend
npx serve -s dist -p 3000
```

---

## Cost Estimate

### Railway.app (Free Tier)
- $5 free credit per month
- 500 hours of execution time
- PostgreSQL included
- **Good for:** Development, small projects

### Vercel (Free Tier)
- Unlimited bandwidth
- 100 GB-hours
- Automatic SSL
- **Good for:** Any size frontend

### Scaling Up
When you outgrow free tiers:
- Railway Pro: $20/month
- Azure App Service: $50-200/month
- AWS EC2 + RDS: $30-150/month

---

## Troubleshooting

### "Cannot connect to database"
- Check Railway PostgreSQL is running
- Verify connection string in environment variables
- Ensure migrations were applied

### "CORS error"
- Add your Vercel URL to CORS policy in Program.cs
- Redeploy backend
- Clear browser cache

### "SignalR not connecting"
- Verify WebSocket support is enabled
- Check JWT token is being sent in query string
- Ensure CORS includes AllowCredentials

---

## Next Steps After Deployment
1. Set up custom domain (Vercel: free, Railway: $5/month)
2. Configure SSL certificates (automatic on both platforms)
3. Add monitoring and logging
4. Set up CI/CD pipeline with GitHub Actions
5. Implement rate limiting and DDoS protection
