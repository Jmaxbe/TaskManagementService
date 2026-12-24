using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="RabbitOutboxMessage"/>.
/// </summary>
public sealed class RabbitOutboxMessageConfiguration : IEntityTypeConfiguration<RabbitOutboxMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RabbitOutboxMessage> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        OutboxMessageConfiguration.Configure(builder, "rabbit_outbox");
    }
}
