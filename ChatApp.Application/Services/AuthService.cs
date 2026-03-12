using ChatApp.Application.DTOs;
using ChatApp.Application.Interfaces;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Interfaces;

namespace ChatApp.Application.Services;

/// <summary>
/// Authentication business logic — the BRAIN of the auth system.
/// 
/// ARCHITECTURE NOTES:
/// - This class knows NOTHING about EF Core, PostgreSQL, or JWT libraries.
/// - It depends only on interfaces (IUserRepository, IJwtTokenGenerator).
/// - All the "how" is delegated to infrastructure implementations.
/// - This is where business RULES live: "email must be unique", "password must match", etc.
/// 
/// WHY THIS MATTERS AT SCALE:
/// - At FAANG, business rules change frequently (product decisions).
/// - Infrastructure changes rarely (PostgreSQL stays for years).
/// - Keeping them separate means product changes don't risk breaking DB code.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(IUserRepository userRepository, IJwtTokenGenerator jwtTokenGenerator)
    {
        _userRepository = userRepository;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        // 1. Check if email already exists
        if (await _userRepository.ExistsByEmailAsync(request.Email, cancellationToken))
            throw new InvalidOperationException("A user with this email already exists.");

        // 2. Check if username already exists
        if (await _userRepository.ExistsByUsernameAsync(request.Username, cancellationToken))
            throw new InvalidOperationException("A user with this username already exists.");

        // 3. Hash the password using BCrypt
        // Work factor 12 = ~250ms per hash. This is intentionally slow.
        // An attacker trying 1 billion passwords would need ~8,000 years.
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12);

        // 4. Create the domain entity via factory method (enforces invariants)
        var user = User.Create(request.Username, request.Email, passwordHash);

        // 5. Persist to database
        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        // 6. Generate JWT token
        var token = _jwtTokenGenerator.GenerateToken(user);

        // 7. Return auth response (NEVER include the password hash)
        return new AuthResponse
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Token = token,
            ExpiresAt = _jwtTokenGenerator.GetExpirationTime()
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        // 1. Find user by email
        var user = await _userRepository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken);

        if (user is null)
            throw new UnauthorizedAccessException("Invalid email or password.");

        // 2. Verify password against stored hash
        // BCrypt.Verify compares the plain-text password against the stored hash.
        // It extracts the salt from the hash automatically — no need to store salt separately.
        var isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

        if (!isPasswordValid)
            throw new UnauthorizedAccessException("Invalid email or password.");

        // SECURITY: Same error message for wrong email AND wrong password.
        // This prevents "user enumeration attacks" — attackers can't tell if an email exists.

        // 3. Update last login time
        user.UpdateLastLogin();
        await _userRepository.SaveChangesAsync(cancellationToken);

        // 4. Generate JWT token
        var token = _jwtTokenGenerator.GenerateToken(user);

        return new AuthResponse
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Token = token,
            ExpiresAt = _jwtTokenGenerator.GetExpirationTime()
        };
    }
}
