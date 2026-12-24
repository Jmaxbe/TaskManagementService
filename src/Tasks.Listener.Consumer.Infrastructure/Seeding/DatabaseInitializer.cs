using Microsoft.EntityFrameworkCore;
using Tasks.Listener.Consumer.Infrastructure.Persistence;

namespace Tasks.Listener.Consumer.Infrastructure.Seeding;

/// <summary>
/// Applies consumer listener migrations.
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly ListenerConsumerDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseInitializer"/> class.
    /// </summary>
    /// <param name="dbContext">Database context.</param>
    public DatabaseInitializer(ListenerConsumerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Applies pending migrations.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when migrations are applied.</returns>
    public Task InitializeAsync(CancellationToken cancellationToken)
    {
        return _dbContext.Database.MigrateAsync(cancellationToken);
    }
}
