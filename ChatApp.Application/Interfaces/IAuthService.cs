using ChatApp.Application.DTOs;

namespace ChatApp.Application.Interfaces;

/// <summary>
/// Auth service contract — defines WHAT auth operations exist.
/// The implementation contains the actual business logic.
/// </summary>
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
