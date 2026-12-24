using Microsoft.EntityFrameworkCore;
using Tasks.Listener.Consumer.Domain.Entities;

namespace Tasks.Listener.Consumer.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the consumer listener database.
/// </summary>
public sealed class ListenerConsumerDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListenerConsumerDbContext"/> class.
    /// </summary>
    /// <param name="options"><see cref="DbContextOptions{ListenerConsumerDbContext}"/>.</param>
    public ListenerConsumerDbContext(DbContextOptions<ListenerConsumerDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets the stored events set.
    /// </summary>
    public DbSet<StoredEvent> Events => Set<StoredEvent>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ListenerConsumerDbContext).Assembly);
    }
}
