using ChatApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatApp.Infrastructure.Data.Configurations;

/// <summary>
/// EF Core configuration for the Messages table.
/// 
/// INDEX STRATEGY (critical for chat performance):
/// - Composite index on (SenderId, ReceiverId, SentAt DESC):
///   This covers the most common query: "Get conversation between user A and B, newest first"
///   Without this index, every conversation load does a full table scan.
///   At 1M messages, that's seconds. With the index, it's milliseconds.
/// </summary>
public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("messages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Content)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(m => m.SentAt)
            .IsRequired();

        builder.Property(m => m.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        // Relationships — a message belongs to a Sender and a Receiver
        builder.HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict); // Don't cascade-delete messages when user is deleted

        builder.HasOne(m => m.Receiver)
            .WithMany()
            .HasForeignKey(m => m.ReceiverId)
            .OnDelete(DeleteBehavior.Restrict);

        // Composite index for conversation queries — THE most important index in a chat system
        builder.HasIndex(m => new { m.SenderId, m.ReceiverId, m.SentAt })
            .HasDatabaseName("IX_messages_conversation");

        // Index for "get all messages for a user" queries
        builder.HasIndex(m => new { m.ReceiverId, m.SentAt })
            .HasDatabaseName("IX_messages_receiver_time");

        // Global query filter — exclude soft-deleted messages
        builder.HasQueryFilter(m => !m.IsDeleted);
    }
}
