namespace ChatApp.Domain.Entities;

/// <summary>
/// Core User entity — the heart of the Chat system.
/// 
/// DESIGN DECISIONS:
/// 1. Private setters: Only the entity itself controls state changes.
///    This prevents external code from setting invalid state.
/// 2. Factory method (Create): Centralizes validation and object creation.
///    Every User in the system MUST go through this method.
/// 3. CreatedAt set automatically: No caller can fake the creation time.
/// 4. IsActive flag: Soft deletes are industry standard. Hard deletes lose audit trails.
///    At WhatsApp/Slack, users are deactivated, never deleted.
/// </summary>
public class User
{
    // Private parameterless constructor for EF Core (it needs this for materialization)
    private User() { }

    public Guid Id { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>
    /// Factory method — the ONLY way to create a User.
    /// This is a DDD pattern used at scale to enforce invariants.
    /// </summary>
    public static User Create(string username, string email, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username cannot be empty.", nameof(username));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty.", nameof(email));

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash cannot be empty.", nameof(passwordHash));

        return new User
        {
            Id = Guid.NewGuid(),
            Username = username.Trim().ToLowerInvariant(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
    }

    /// <summary>
    /// Update login timestamp. Domain logic stays in the entity.
    /// </summary>
    public void UpdateLastLogin()
    {
        LastLoginAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Soft delete — deactivate instead of removing from DB.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }
}