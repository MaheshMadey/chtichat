using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Data.Configurations;

/// <summary>
/// EF Core entity configuration for the User table.
/// 
/// WHY SEPARATE CONFIGURATION FILES?
/// - Keeps DbContext clean (imagine 50+ entities with inline config — nightmare)
/// - Each entity's DB mapping is in one place (Single Responsibility Principle)
/// - At FAANG scale, different teams can own different configurations
/// - Indexes, constraints, and column types are DB concerns, NOT domain concerns
/// </summary>
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // Table name
        builder.ToTable("users");

        // Primary key
        builder.HasKey(u => u.Id);

        // Username: required, unique, max length, indexed
        builder.Property(u => u.Username)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(u => u.Username)
            .IsUnique();

        // Email: required, unique, max length, indexed
        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasIndex(u => u.Email)
            .IsUnique();

        // PasswordHash: required (BCrypt hashes are ~60 chars)
        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(256);

        // CreatedAt: required, default to UTC now at DB level
        builder.Property(u => u.CreatedAt)
            .IsRequired();

        // IsActive: required, default true
        builder.Property(u => u.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Global query filter: automatically exclude deactivated users from all queries.
        // This is a powerful EF Core feature used in production to implement soft deletes.
        // You can bypass it with .IgnoreQueryFilters() when needed (e.g., admin panel).
        builder.HasQueryFilter(u => u.IsActive);
    }
}
