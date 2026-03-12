using ChatApp.Infrastructure;
using ChatApp.API.Hubs;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ──────────────────────────────────────────────
// 1. SERVICE REGISTRATION (before Build)
// ──────────────────────────────────────────────
// ALL service registrations MUST happen before builder.Build().
// Build() seals the DI container — adding services after fails silently or throws.
// This is a common production bug that causes hard-to-debug issues.

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// CORS — allow the React frontend to call this API.
// Without CORS, browsers block cross-origin requests (different ports = different origins).
// In production, you'd restrict this to your actual domain.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(
            "http://localhost:5173",  // Vite dev server (development)
            "https://chtichat.vercel.app",  // Replace with your actual Vercel URL
            "https://*.vercel.app"  // Allow all Vercel preview deployments
        )
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials(); // Required for SignalR
    });
});

// Register Infrastructure services (DB, future: Redis, RabbitMQ)
// Notice: API doesn't know about ChatDbContext — it just calls AddInfrastructure()
// This is Clean Architecture in action.
builder.Services.AddInfrastructure(builder.Configuration);

// ── SignalR ──────────────────────────────────────────
// Adds the SignalR hub services to DI.
// In production with multiple servers, you'd chain .AddStackExchangeRedis()
// to use Redis as a backplane for cross-server message routing.
builder.Services.AddSignalR();

// ──────────────────────────────────────────────
// 2. BUILD THE APP (seals the DI container)
// ──────────────────────────────────────────────
var app = builder.Build();


// ──────────────────────────────────────────────
// 2.5 AUTO-RUN DATABASE MIGRATIONS (Production)
// ──────────────────────────────────────────────
// This automatically applies pending migrations on startup
// so you don't need shell access on free hosting tiers
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ChatApp.Infrastructure.Data.ChatDbContext>();
    try
    {
        dbContext.Database.Migrate();
        Console.WriteLine("✅ Database migrations applied successfully");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Migration failed: {ex.Message}");
    }
}

// ──────────────────────────────────────────────
// 3. MIDDLEWARE PIPELINE (order matters!)
// ──────────────────────────────────────────────
// Middleware executes in the order registered.
// In production: Auth → CORS → Routing → Endpoints

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

// MIDDLEWARE ORDER MATTERS!
// Authentication must come before Authorization.
// UseAuthentication = "Who are you?" (validates JWT token)
// UseAuthorization = "What can you do?" (checks [Authorize] attributes)
// Wrong order = auth silently fails. A classic production bug.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ── SignalR Hub Endpoint ─────────────────────────────
// Maps the ChatHub to /chathub path.
// Clients connect via WebSocket: ws://localhost:5243/chathub?access_token=xxx
// The path must match what we configured in JwtBearerEvents.OnMessageReceived.
app.MapHub<ChatHub>("/chathub");

app.Run();
