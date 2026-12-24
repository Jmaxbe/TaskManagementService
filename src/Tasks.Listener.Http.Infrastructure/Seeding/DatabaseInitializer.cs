using Microsoft.EntityFrameworkCore;
using Tasks.Listener.Http.Infrastructure.Persistence;

namespace Tasks.Listener.Http.Infrastructure.Seeding;

/// <summary>
/// Applies HTTP listener migrations.
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly ListenerHttpDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseInitializer"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="ListenerHttpDbContext"/>.</param>
    public DatabaseInitializer(ListenerHttpDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Applies pending migrations.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when migrations are applied.</returns>
    public Task InitializeAsync(CancellationToken cancellationToken)
    {
        return _dbContext.Database.MigrateAsync(cancellationToken);
    }
}
