using System.ComponentModel.DataAnnotations;

namespace ChatApp.Application.DTOs;

/// <summary>
/// DTO for user registration requests.
/// 
/// WHY DTOs AND NOT THE ENTITY DIRECTLY?
/// - Security: Clients should never send/receive domain entities.
///   If you bind directly to User, an attacker could send { "IsActive": false, "Id": "some-guid" }
/// - Validation: DTOs carry validation attributes. Domain entities enforce business rules.
///   These are different responsibilities.
/// - Decoupling: Your API contract (DTO shape) is independent of your DB schema.
///   You can change the User entity without breaking the API.
/// </summary>
public class RegisterRequest
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    public string Password { get; set; } = string.Empty;
}
