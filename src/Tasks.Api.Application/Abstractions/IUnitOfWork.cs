namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Unit of work for persisting aggregate changes.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves pending changes.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The number of state entries written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Executes an action inside a database transaction and commits on success.
    /// </summary>
    /// <param name="action">Transactional callback.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the transaction commits.</returns>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken);
}
