using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tasks.Listener.Http.Application.Abstractions;
using Tasks.Listener.Http.Application.Events;

namespace Tasks.Listener.Http.Infrastructure.Persistence;

/// <summary>
/// EF Core unit of work.
/// </summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly ListenerHttpDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfUnitOfWork"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="ListenerHttpDbContext"/>.</param>
    public EfUnitOfWork(ListenerHttpDbContext dbContext)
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
