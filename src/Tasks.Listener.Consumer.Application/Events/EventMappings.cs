using System.Text.Json;
using BuildingBlocks.Contracts;
using Tasks.Listener.Consumer.Domain.Entities;

namespace Tasks.Listener.Consumer.Application.Events;

/// <summary>
/// Manual mapping from stored events to API responses.
/// </summary>
public static class EventMappings
{
    /// <summary>
    /// Maps a stored event to an API response.
    /// </summary>
    /// <param name="storedEvent"><see cref="StoredEvent"/>.</param>
    /// <returns>API response.</returns>
    public static EventResponse ToResponse(StoredEvent storedEvent)
    {
        ArgumentNullException.ThrowIfNull(storedEvent);
        using var document = JsonDocument.Parse(storedEvent.PayloadJson);
        return new EventResponse(
            storedEvent.Id,
            storedEvent.OccurredAt,
            storedEvent.ActorUserId,
            storedEvent.ProjectId,
            storedEvent.TaskId,
            storedEvent.EventType,
            document.RootElement.Clone(),
            storedEvent.ContractVersion);
    }

    /// <summary>
    /// Maps an envelope to a stored event.
    /// </summary>
    /// <param name="envelope"><see cref="TaskEventEnvelope"/>.</param>
    /// <param name="receivedAt"><see cref="DateTimeOffset"/>.</param>
    /// <returns>Stored event.</returns>
    public static StoredEvent ToStored(TaskEventEnvelope envelope, DateTimeOffset receivedAt)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return new StoredEvent
        {
            Id = envelope.EventId,
            OccurredAt = envelope.OccurredAt,
            ActorUserId = envelope.ActorUserId,
            ProjectId = envelope.ProjectId,
            TaskId = envelope.TaskId,
            EventType = envelope.EventType.ToString(),
            PayloadJson = envelope.Payload.GetRawText(),
            ContractVersion = envelope.ContractVersion,
            ReceivedAt = receivedAt,
        };
    }
}
