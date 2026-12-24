using BuildingBlocks.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Listener.Http.Application.Events;

namespace Tasks.Listener.Http.Controllers;

/// <summary>
/// Event ingest and read endpoints.
/// </summary>
[ApiController]
[Route("api/v1/events")]
public sealed class EventsController : ControllerBase
{
    private readonly EventIngestService _ingest;
    private readonly EventQueryService _query;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventsController"/> class.
    /// </summary>
    /// <param name="ingest"><see cref="EventIngestService"/>.</param>
    /// <param name="query"><see cref="EventQueryService"/>.</param>
    public EventsController(EventIngestService ingest, EventQueryService query)
    {
        _ingest = ingest;
        _query = query;
    }

    /// <summary>
    /// Accepts an event from Tasks.Api. Requires a service JWT with audience <c>tasks-listener</c>.
    /// </summary>
    /// <param name="envelope"><see cref="TaskEventEnvelope"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Accepted when stored or already present.</returns>
    [HttpPost]
    [Authorize(AuthenticationSchemes = "Service")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Ingest([FromBody] TaskEventEnvelope envelope, CancellationToken cancellationToken)
    {
        await _ingest.IngestAsync(envelope, cancellationToken).ConfigureAwait(false);
        return Accepted();
    }

    /// <summary>
    /// Lists events of tasks the caller may access.
    /// </summary>
    /// <param name="request"><see cref="EventListRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Paginated events.</returns>
    [HttpGet]
    [Authorize(AuthenticationSchemes = "User")]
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
    [Authorize(AuthenticationSchemes = "User")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<EventResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var stored = await _query.GetAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(stored);
    }
}
