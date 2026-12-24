using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Tasks.Listener.Http.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core migrations.
/// </summary>
public sealed class ListenerHttpDbContextFactory : IDesignTimeDbContextFactory<ListenerHttpDbContext>
{
    /// <inheritdoc />
    public ListenerHttpDbContext CreateDbContext(string[] args)
    {
        _ = args;
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ListenerHttp");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Host=localhost;Port=5432;Database=listener_http;Username=postgres;Password=postgres";
        }

        var options = new DbContextOptionsBuilder<ListenerHttpDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new ListenerHttpDbContext(options);
    }
}
