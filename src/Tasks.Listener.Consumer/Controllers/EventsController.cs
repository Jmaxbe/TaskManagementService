using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Listener.Consumer.Application.Events;

namespace Tasks.Listener.Consumer.Controllers;

/// <summary>
/// Event read endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/events")]
public sealed class EventsController : ControllerBase
{
    private readonly EventQueryService _query;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventsController"/> class.
    /// </summary>
    /// <param name="query"><see cref="EventQueryService"/>.</param>
    public EventsController(EventQueryService query)
    {
        _query = query;
    }

    /// <summary>
    /// Lists events of tasks the caller may access.
    /// </summary>
    /// <param name="request"><see cref="EventListRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Paginated events.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(EventListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<EventListResponse>> List(
        [FromQuery] EventListRequest request,
        CancellationToken cancellationToken)
    {
        var list = await _query.ListAsync(request, cancellationToken).ConfigureAwait(false);
        return Ok(list);
    }

    /// <summary>
    /// Returns one event when the caller may access its task.
    /// </summary>
    /// <param name="id">Event identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The stored event.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<EventResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var stored = await _query.GetAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(stored);
    }
}
