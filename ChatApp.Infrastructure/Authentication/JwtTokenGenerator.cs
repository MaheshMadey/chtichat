using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ChatApp.Application.Interfaces;
using ChatApp.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ChatApp.Infrastructure.Authentication;

/// <summary>
/// Generates JWT tokens for authenticated users.
/// 
/// HOW JWT WORKS (interview gold):
/// 1. A JWT has 3 parts: Header.Payload.Signature
/// 2. Header: algorithm used (HS256)
/// 3. Payload: claims (user id, email, expiration) — this is NOT encrypted, just encoded!
/// 4. Signature: HMAC-SHA256(Header + Payload, secret_key)
/// 
/// The server never stores the token. It verifies the signature on each request.
/// This is STATELESS authentication — critical for horizontal scaling.
/// If you have 10 API servers behind a load balancer, any server can verify any token.
/// No shared session store needed.
/// 
/// AT FAANG SCALE:
/// - Token expiration is short (30-60 min) to limit damage if stolen
/// - Refresh tokens are used for longer sessions (we'll add this later)
/// - Claims encode user permissions — checked on every request without hitting the DB
/// </summary>
public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtSettings _jwtSettings;

    public JwtTokenGenerator(IOptions<JwtSettings> jwtSettings)
    {
        _jwtSettings = jwtSettings.Value;
    }

    public string GenerateToken(User user)
    {
        // Claims = pieces of information about the user embedded in the token.
        // The API can read these without hitting the database on every request.
        var claims = new List<Claim>
        {
            // Sub (subject) = the user's unique identifier. Standard JWT claim.
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),

            // Email claim
            new(JwtRegisteredClaimNames.Email, user.Email),

            // Custom claim for username
            new("username", user.Username),

            // Jti (JWT ID) = unique identifier for this specific token.
            // Used to prevent replay attacks and enable token revocation.
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Create the signing key from our secret
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));

        // HMAC-SHA256 = the algorithm used to sign the token
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: GetExpirationTime(),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public DateTime GetExpirationTime()
    {
        return DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes);
    }
}
