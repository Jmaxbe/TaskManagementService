using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tasks.Listener.Consumer.Application.Abstractions;
using Tasks.Listener.Consumer.Application.Events;

namespace Tasks.Listener.Consumer.Infrastructure.Persistence;

/// <summary>
/// EF Core unit of work.
/// </summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly ListenerConsumerDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfUnitOfWork"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="ListenerConsumerDbContext"/>.</param>
    public EfUnitOfWork(ListenerConsumerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw new DuplicateEventException();
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgres && postgres.SqlState == "23505";
    }
}
