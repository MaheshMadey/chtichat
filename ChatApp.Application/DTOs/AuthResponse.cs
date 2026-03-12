namespace ChatApp.Application.DTOs;

/// <summary>
/// Returned after successful login/registration.
/// 
/// NOTICE: We return the token + basic user info, but NEVER the password hash.
/// The client stores this JWT token and sends it with every subsequent request.
/// </summary>
public class AuthResponse
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
