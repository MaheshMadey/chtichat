# Quick Deployment Script for Docker
# Run this to deploy locally with Docker

Write-Host "🚀 ChatApp Docker Deployment" -ForegroundColor Cyan
Write-Host "================================" -ForegroundColor Cyan
Write-Host ""

# Check if Docker is running
try {
    docker version | Out-Null
    Write-Host "✅ Docker is running" -ForegroundColor Green
} catch {
    Write-Host "❌ Docker is not running. Please start Docker Desktop." -ForegroundColor Red
    exit 1
}

# Check if .env.docker exists
if (-not (Test-Path ".env.docker")) {
    Write-Host "❌ .env.docker not found. Creating from example..." -ForegroundColor Yellow
    Copy-Item ".env.production.example" ".env.docker"
    Write-Host "⚠️  Please edit .env.docker with your secrets before continuing!" -ForegroundColor Yellow
    exit 1
}

# Build and start containers
Write-Host ""
Write-Host "📦 Building containers..." -ForegroundColor Cyan
docker-compose --env-file .env.docker build

Write-Host ""
Write-Host "🎬 Starting services..." -ForegroundColor Cyan
docker-compose --env-file .env.docker up -d

# Wait for services to be healthy
Write-Host ""
Write-Host "⏳ Waiting for services to be ready..." -ForegroundColor Cyan
Start-Sleep -Seconds 10

# Apply database migrations
Write-Host ""
Write-Host "📊 Applying database migrations..." -ForegroundColor Cyan
docker-compose --env-file .env.docker exec api dotnet ef database update --project /src/ChatApp.Infrastructure --startup-project /src/ChatApp.API

Write-Host ""
Write-Host "✅ Deployment complete!" -ForegroundColor Green
Write-Host ""
Write-Host "🌐 Your app is running at:" -ForegroundColor Cyan
Write-Host "   Backend API: http://localhost:5000" -ForegroundColor White
Write-Host "   Frontend:    http://localhost:3000" -ForegroundColor White
Write-Host "   Database:    localhost:5432" -ForegroundColor White
Write-Host ""
Write-Host "📝 View logs: docker-compose logs -f" -ForegroundColor Yellow
Write-Host "⏹️  Stop: docker-compose down" -ForegroundColor Yellow
