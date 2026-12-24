using System.Text.Json;
using BuildingBlocks.Contracts;

namespace Tasks.Listener.Consumer.Application.Events;

/// <summary>
/// Pagination query for event lists.
/// </summary>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Page size.</param>
public sealed record EventListRequest(int Page = 1, int PageSize = EventListRules.DefaultPageSize);

/// <summary>
/// Stored event returned by the read API.
/// </summary>
/// <param name="EventId">Event identifier.</param>
/// <param name="OccurredAt">UTC occurrence timestamp.</param>
/// <param name="ActorUserId">Actor user identifier.</param>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="TaskId">Task identifier.</param>
/// <param name="EventType">Event type name.</param>
/// <param name="Payload">Event payload.</param>
/// <param name="ContractVersion">Contract version.</param>
public sealed record EventResponse(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ActorUserId,
    Guid ProjectId,
    Guid TaskId,
    string EventType,
    JsonElement Payload,
    int ContractVersion);

/// <summary>
/// Paginated event list.
/// </summary>
/// <param name="Items"><see cref="EventResponse"/>.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Page size.</param>
/// <param name="TotalCount">Total visible events.</param>
public sealed record EventListResponse(
    IEnumerable<EventResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

/// <summary>
/// Result of ingesting an event.
/// </summary>
/// <param name="Duplicate">Whether the event identifier was already stored.</param>
public sealed record IngestEventResult(bool Duplicate);
