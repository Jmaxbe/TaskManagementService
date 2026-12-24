namespace Tasks.Listener.Consumer.Domain.Entities;

/// <summary>
/// Event persisted by the consumer listener.
/// </summary>
public sealed class StoredEvent
{
    /// <summary>
    /// Gets or sets the event identifier used for deduplication.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the UTC occurrence timestamp.
    /// </summary>
    public DateTimeOffset OccurredAt { get; set; }

    /// <summary>
    /// Gets or sets the actor user identifier.
    /// </summary>
    public Guid ActorUserId { get; set; }

    /// <summary>
    /// Gets or sets the project identifier.
    /// </summary>
    public Guid ProjectId { get; set; }

    /// <summary>
    /// Gets or sets the task identifier.
    /// </summary>
    public Guid TaskId { get; set; }

    /// <summary>
    /// Gets or sets the event type name.
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the serialized payload JSON.
    /// </summary>
    public string PayloadJson { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the contract version.
    /// </summary>
    public int ContractVersion { get; set; }

    /// <summary>
    /// Gets or sets the UTC time when the listener stored the event.
    /// </summary>
    public DateTimeOffset ReceivedAt { get; set; }
}
