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
        _ = args;
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ListenerConsumer");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Host=localhost;Port=5432;Database=listener_consumer;Username=postgres;Password=postgres";
        }

        var options = new DbContextOptionsBuilder<ListenerConsumerDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new ListenerConsumerDbContext(options);
    }
}
