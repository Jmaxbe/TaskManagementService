using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Listener.Consumer.Domain.Entities;

namespace Tasks.Listener.Consumer.Infrastructure.Persistence;

/// <summary>
/// EF Core mapping for <see cref="StoredEvent"/>.
/// </summary>
public sealed class StoredEventConfiguration : IEntityTypeConfiguration<StoredEvent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StoredEvent> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("events");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.EventType).HasMaxLength(64).IsRequired();
        builder.Property(item => item.PayloadJson).IsRequired();
        builder.HasIndex(item => item.TaskId);
        builder.HasIndex(item => item.ProjectId);
        builder.HasIndex(item => item.OccurredAt);
    }
}
