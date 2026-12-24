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
        var options = new DbContextOptionsBuilder<ListenerHttpDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=listener_http;Username=postgres;Password=postgres")
            .Options;
        return new ListenerHttpDbContext(options);
    }
}
