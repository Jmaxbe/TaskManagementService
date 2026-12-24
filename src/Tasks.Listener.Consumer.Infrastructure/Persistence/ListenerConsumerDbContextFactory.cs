using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Tasks.Listener.Consumer.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core migrations.
/// </summary>
public sealed class ListenerConsumerDbContextFactory : IDesignTimeDbContextFactory<ListenerConsumerDbContext>
{
    /// <inheritdoc />
    public ListenerConsumerDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ListenerConsumerDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=listener_consumer;Username=postgres;Password=postgres")
            .Options;
        return new ListenerConsumerDbContext(options);
    }
}
