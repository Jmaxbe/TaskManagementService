namespace Tasks.Api.Infrastructure.Persistence.Outbox;

/// <summary>
/// Shared outbox row shape for a single delivery channel.
/// </summary>
public abstract class OutboxMessage
{
    /// <summary>
    /// Gets or sets the row identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the domain event identifier shared by both channels.
    /// </summary>
    public Guid EventId { get; set; }

    /// <summary>
    /// Gets or sets the serialized event envelope.
    /// </summary>
    public string PayloadJson { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the event type name.
    /// </summary>
    public string EventType { get; set; } = string.Empty;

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
    /// Gets or sets the contract version.
    /// </summary>
    public int ContractVersion { get; set; }

    /// <summary>
    /// Gets or sets the delivery status.
    /// </summary>
    public OutboxStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the number of delivery attempts.
    /// </summary>
    public int AttemptCount { get; set; }

    /// <summary>
    /// Gets or sets the UTC time when the next attempt may run.
    /// </summary>
    public DateTimeOffset NextAttemptAt { get; set; }

    /// <summary>
    /// Gets or sets the last delivery error, if any.
    /// </summary>
    public string? LastError { get; set; }

    /// <summary>
    /// Gets or sets the UTC time when the row was processed.
    /// </summary>
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC time when the row was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>
/// HTTP delivery outbox row for <c>Tasks.Listener.Http</c>.
/// </summary>
public sealed class SyncOutboxMessage : OutboxMessage
{
}

/// <summary>
/// RabbitMQ delivery outbox row for <c>Tasks.Listener.Consumer</c>.
/// </summary>
public sealed class RabbitOutboxMessage : OutboxMessage
{
}
