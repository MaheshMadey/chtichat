using System.Security.Claims;
using ChatApp.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatApp.API.Controllers;

/// <summary>
/// REST endpoints for user data.
/// The frontend needs a user list for the sidebar (who can I chat with?).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepository;

    public UsersController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    /// <summary>
    /// GET /api/users
    /// Returns all users except the currently authenticated user.
    /// Used to populate the sidebar contact list.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var currentUserId = GetUserId();
        var users = await _userRepository.GetAllAsync(cancellationToken);

        var response = users
            .Where(u => u.Id != currentUserId)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.CreatedAt,
                u.LastLoginAt
            })
            .ToList();

        return Ok(response);
    }

    /// <summary>
    /// GET /api/users/me
    /// Returns the currently authenticated user's info.
    /// </summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);

        if (user is null)
            return NotFound();

        return Ok(new
        {
            user.Id,
            user.Username,
            user.Email,
            user.CreatedAt,
            user.LastLoginAt
        });
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        return Guid.Parse(userIdClaim!);
    }
}
