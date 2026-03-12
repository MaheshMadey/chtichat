using System.Text;
using ChatApp.Application.Interfaces;
using ChatApp.Application.Services;
using ChatApp.Domain.Interfaces;
using ChatApp.Infrastructure.Authentication;
using ChatApp.Infrastructure.Data;
using ChatApp.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ChatApp.Infrastructure;

/// <summary>
/// Extension method to register all Infrastructure-layer services.
/// 
/// WHY THIS PATTERN EXISTS:
/// - The API layer should NOT know about concrete infrastructure classes like ChatDbContext.
/// - Each layer is responsible for registering its own services.
/// - This allows swapping infrastructure (e.g., PostgreSQL → MySQL) without touching the API layer.
/// - At scale (FAANG), teams own layers independently. The DB team can change internals freely.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── Database ──────────────────────────────────────────
        services.AddDbContext<ChatDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection")));

        // ── Repositories ─────────────────────────────────────
        // Scoped = one instance per HTTP request.
        // WHY Scoped? Because DbContext is Scoped, and repositories depend on it.
        // Mismatched lifetimes (e.g., Singleton repo + Scoped DbContext) cause bugs.
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();

        // ── Application Services ─────────────────────────────
        services.AddScoped<IAuthService, AuthService>();

        // ── JWT Configuration ────────────────────────────────
        var jwtSettings = new JwtSettings();
        configuration.Bind(JwtSettings.SectionName, jwtSettings);

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        // ── JWT Authentication ───────────────────────────────
        // This tells ASP.NET Core HOW to validate incoming JWT tokens.
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtSettings.Secret)),
                // No clock skew — token expires exactly when it says.
                // Default is 5 minutes of grace, which is too generous for security.
                ClockSkew = TimeSpan.Zero
            };

            // ── SignalR JWT Support ──────────────────────────
            // WebSocket connections CANNOT send custom HTTP headers.
            // So the JWT token is sent via query string: ?access_token=xxx
            // This event handler extracts it and feeds it to the auth pipeline.
            // Without this, SignalR hubs with [Authorize] will always return 401.
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];

                    // Only apply to SignalR hub paths
                    var path = context.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) &&
                        path.StartsWithSegments("/chathub"))
                    {
                        context.Token = accessToken;
                    }
                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization();

        return services;
    }
}
