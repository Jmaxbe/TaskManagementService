namespace Tasks.Listener.Consumer.Application.Abstractions;

/// <summary>
/// Asks Tasks.Api which tasks the current user may access.
/// </summary>
public interface ITaskVisibilityClient
{
    /// <summary>
    /// Determines whether the current user may access the task.
    /// </summary>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when the task is visible.</returns>
    Task<bool> CanAccessAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Filters task identifiers to those visible to the current user.
    /// </summary>
    /// <param name="taskIds">Task identifiers.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Visible task identifiers.</returns>
    Task<IReadOnlySet<Guid>> FilterVisibleAsync(IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken);
}
