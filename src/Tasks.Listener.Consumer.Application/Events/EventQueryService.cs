using BuildingBlocks.Contracts;
using Microsoft.Extensions.Logging;
using Tasks.Listener.Consumer.Application.Abstractions;
using Tasks.Listener.Consumer.Application.Exceptions;

namespace Tasks.Listener.Consumer.Application.Events;

/// <summary>
/// Reads stored events visible to the current user.
/// </summary>
public sealed class EventQueryService
{
    private readonly IStoredEventRepository _events;
    private readonly ITaskVisibilityClient _visibility;
    private readonly ILogger<EventQueryService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventQueryService"/> class.
    /// </summary>
    /// <param name="events"><see cref="IStoredEventRepository"/>.</param>
    /// <param name="visibility"><see cref="ITaskVisibilityClient"/>.</param>
    /// <param name="logger"><see cref="ILogger{EventQueryService}"/>.</param>
    public EventQueryService(
        IStoredEventRepository events,
        ITaskVisibilityClient visibility,
        ILogger<EventQueryService> logger)
    {
        _events = events;
        _visibility = visibility;
        _logger = logger;
    }

    /// <summary>
    /// Lists events of tasks the caller may access.
    /// </summary>
    /// <param name="request"><see cref="EventListRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Paginated visible events.</returns>
    public async Task<EventListResponse> ListAsync(EventListRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1
            ? EventListRules.DefaultPageSize
            : Math.Min(request.PageSize, EventListRules.MaxPageSize);
        var taskIds = await _events.ListDistinctTaskIdsAsync(cancellationToken);
        var visibleIds = await FilterVisibleInBatchesAsync(taskIds, cancellationToken);
        var stored = await _events.ListVisiblePageAsync(
                new VisibleEventPageQuery(visibleIds, page, pageSize),
                cancellationToken);
        return new EventListResponse(
            stored.Items.Select(EventMappings.ToResponse),
            page,
            pageSize,
            stored.TotalCount);
    }

    /// <summary>
    /// Returns one event when the caller may access its task.
    /// </summary>
    /// <param name="eventId">Event identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The stored event.</returns>
    public async Task<EventResponse> GetAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var stored = await _events.GetByIdAsync(eventId, cancellationToken);
        if (stored is null)
        {
            await _visibility.FilterVisibleAsync([], cancellationToken);
            throw new NotFoundListenerException("Event was not found.");
        }
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["ProjectId"] = stored.ProjectId,
            ["TaskId"] = stored.TaskId,
        }))
        {
            var visible = await _visibility.CanAccessAsync(stored.TaskId, cancellationToken);
            if (!visible)
            {
                throw new NotFoundListenerException("Event was not found.");
            }

            return EventMappings.ToResponse(stored);
        }
    }

    private async Task<IEnumerable<Guid>> FilterVisibleInBatchesAsync(
        IEnumerable<Guid> taskIds,
        CancellationToken cancellationToken)
    {
        var visible = new List<Guid>();
        foreach (var chunk in taskIds.Distinct().Chunk(TaskVisibilityLimits.MaxBatchSize))
        {
            var batch = await _visibility.FilterVisibleAsync(chunk, cancellationToken);
            visible.AddRange(batch);
        }

        return visible;
    }
}
