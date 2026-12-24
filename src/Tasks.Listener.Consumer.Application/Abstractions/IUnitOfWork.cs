namespace Tasks.Listener.Consumer.Application.Abstractions;

/// <summary>
/// Unit of work for persisting listener changes.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves pending changes.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The number of state entries written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
