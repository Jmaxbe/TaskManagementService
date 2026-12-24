using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// Shared EF Core mapping for outbox tables.
/// </summary>
internal static class OutboxMessageConfiguration
{
    /// <summary>
    /// Configures an outbox entity on the given table.
    /// </summary>
    /// <typeparam name="TMessage">Outbox row type.</typeparam>
    /// <param name="builder">EF entity builder.</param>
    /// <param name="tableName">Table name.</param>
    public static void Configure<TMessage>(EntityTypeBuilder<TMessage> builder, string tableName)
        where TMessage : OutboxMessage
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable(tableName);
        builder.HasKey(message => message.Id);
        builder.Property(message => message.PayloadJson).IsRequired();
        builder.Property(message => message.EventType).HasMaxLength(64).IsRequired();
        builder.Property(message => message.LastError).HasMaxLength(2000);
        builder.Property(message => message.Status).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(message => message.EventId).IsUnique();
        builder.HasIndex(message => new { message.Status, message.NextAttemptAt });
        builder.HasIndex(message => message.TaskId);
    }
}
