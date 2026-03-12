using ChatApp.Domain.Entities;

namespace ChatApp.Domain.Interfaces;

/// <summary>
/// Repository contract for User data access.
/// 
/// WHY THIS LIVES IN DOMAIN (not Infrastructure):
/// - Domain defines WHAT it needs, Infrastructure defines HOW.
/// - This is the Dependency Inversion Principle (SOLID "D").
/// - The Application layer depends on this interface, NOT on EF Core or PostgreSQL.
/// - You can swap databases without changing any business logic.
/// 
/// WHY ASYNC:
/// - DB calls are I/O-bound operations. Blocking threads kills throughput.
/// - A chat system with 10K concurrent users MUST use async I/O.
/// - At FAANG scale, a single blocked thread can cascade into thread pool starvation.
/// </summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
