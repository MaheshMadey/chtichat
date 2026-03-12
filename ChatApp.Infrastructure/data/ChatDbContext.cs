using Microsoft.EntityFrameworkCore;
using ChatApp.Domain.Entities;

namespace ChatApp.Infrastructure.Data;

/// <summary>
/// The single gateway to the database.
/// 
/// WHY DbContext MATTERS:
/// - It's the Unit of Work pattern — tracks all changes and commits them atomically.
/// - One DbContext per HTTP request (Scoped lifetime) is the industry standard.
/// - At scale, you might have read replicas (separate DbContext for reads vs writes).
/// </summary>
public class ChatDbContext : DbContext
{
    public ChatDbContext(DbContextOptions<ChatDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Message> Messages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Automatically apply ALL IEntityTypeConfiguration<T> classes in this assembly.
        // This means you never have to manually register configurations — just create them.
        // At FAANG scale with 50+ entities, this saves a lot of maintenance overhead.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ChatDbContext).Assembly);
    }
}