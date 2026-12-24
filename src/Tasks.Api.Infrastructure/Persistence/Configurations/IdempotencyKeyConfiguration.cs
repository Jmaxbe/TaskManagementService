using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Tasks;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="IdempotencyKey"/>.
/// </summary>
public sealed class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
{
    /// <summary>
    /// Unique user and key index.
    /// </summary>
    public const string UserKeyIndex = "IX_idempotency_keys_UserId_Key";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("idempotency_keys");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Key).HasMaxLength(IdempotencyRules.MaxKeyLength).IsRequired();
        builder.Property(item => item.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.Property(item => item.ExpiresAt).IsRequired();
        builder.HasIndex(item => new { item.UserId, item.Key })
            .IsUnique()
            .HasDatabaseName(UserKeyIndex);
        builder.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Task)
            .WithMany()
            .HasForeignKey(item => item.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
