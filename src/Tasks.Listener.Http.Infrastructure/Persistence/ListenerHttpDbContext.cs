using Microsoft.EntityFrameworkCore;
using Tasks.Listener.Http.Domain.Entities;

namespace Tasks.Listener.Http.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the HTTP listener database.
/// </summary>
public sealed class ListenerHttpDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListenerHttpDbContext"/> class.
    /// </summary>
    /// <param name="options"><see cref="DbContextOptions{ListenerHttpDbContext}"/>.</param>
    public ListenerHttpDbContext(DbContextOptions<ListenerHttpDbContext> options)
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
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ListenerHttpDbContext).Assembly);
    }
}
