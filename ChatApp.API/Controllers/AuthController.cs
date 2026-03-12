using ChatApp.Application.DTOs;
using ChatApp.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ChatApp.API.Controllers;

/// <summary>
/// Authentication endpoints — the front door of the system.
/// 
/// CONTROLLER RULES (FAANG standard):
/// 1. Controllers should be THIN — no business logic here.
/// 2. They only: receive request → call service → return response.
/// 3. Error handling is done via middleware (we'll add that), not try-catch in every action.
/// 4. Always return proper HTTP status codes (201 Created, 401 Unauthorized, etc.)
///    Clients depend on status codes, not response body, to determine success/failure.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Register a new user account.
    /// POST /api/auth/register
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _authService.RegisterAsync(request, cancellationToken);

            // 201 Created is the correct status code for resource creation.
            // NOT 200 OK — that's for retrieval. HTTP semantics matter in production APIs.
            return CreatedAtAction(nameof(Register), new { id = response.Id }, response);
        }
        catch (InvalidOperationException ex)
        {
            // User already exists — 409 Conflict
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Login with existing credentials.
    /// POST /api/auth/login
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _authService.LoginAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            // SECURITY: Don't expose the specific error message to the client.
            // Always return the same generic message for auth failures.
            return Unauthorized(new { error = "Invalid email or password." });
        }
    }
}
