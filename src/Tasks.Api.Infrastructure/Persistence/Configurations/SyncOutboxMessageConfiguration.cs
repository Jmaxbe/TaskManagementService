using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="SyncOutboxMessage"/>.
/// </summary>
public sealed class SyncOutboxMessageConfiguration : IEntityTypeConfiguration<SyncOutboxMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SyncOutboxMessage> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        OutboxMessageConfiguration.Configure(builder, "sync_outbox");
    }
}
