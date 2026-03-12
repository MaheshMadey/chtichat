using ChatApp.Domain.Entities;

namespace ChatApp.Application.Interfaces;

/// <summary>
/// Interface for JWT token generation.
/// 
/// WHY AN INTERFACE FOR TOKEN GENERATION?
/// - Token generation uses cryptographic libraries (System.IdentityModel.Tokens.Jwt).
/// - That's an infrastructure concern, NOT business logic.
/// - By defining this interface here, the Application layer stays pure.
/// - In tests, you can mock this to return fake tokens.
/// </summary>
public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
    DateTime GetExpirationTime();
}
