using System.Text.Json;
using BuildingBlocks.Contracts;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// Writes independent HTTP and RabbitMQ outbox rows in the current database transaction.
/// </summary>
public sealed class OutboxTaskDomainEventSink : ITaskDomainEventSink
{
    private readonly TasksDbContext _dbContext;
    private readonly IClock _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="OutboxTaskDomainEventSink"/> class.
    /// </summary>
    /// <param name="dbContext">Tasks database context.</param>
    /// <param name="clock">Clock.</param>
    public OutboxTaskDomainEventSink(TasksDbContext dbContext, IClock clock)
    {
        _dbContext = dbContext;
        _clock = clock;
    }

    /// <inheritdoc />
    public Task RecordAsync(TaskDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _ = cancellationToken;
        if (!Enum.TryParse<EventType>(domainEvent.EventType, ignoreCase: false, out var eventType))
        {
            throw new InvalidOperationException($"Unknown event type '{domainEvent.EventType}'.");
        }

        var payloadJson = JsonSerializer.Serialize(domainEvent.Payload, JsonSerializerOptionsHelper.Default);
        using var payloadDocument = JsonDocument.Parse(payloadJson);
        var envelope = new TaskEventEnvelope(
            domainEvent.EventId,
            domainEvent.OccurredAt,
            domainEvent.ActorUserId,
            domainEvent.ProjectId,
            domainEvent.TaskId,
            eventType,
            payloadDocument.RootElement.Clone(),
            TaskEvent.CurrentContractVersion);
        var envelopeJson = JsonSerializer.Serialize(envelope, JsonSerializerOptionsHelper.Default);
        var now = _clock.UtcNow;

        _dbContext.SyncOutbox.Add(CreateSync(domainEvent, envelopeJson, now));
        _dbContext.RabbitOutbox.Add(CreateRabbit(domainEvent, envelopeJson, now));
        return Task.CompletedTask;
    }

    private static SyncOutboxMessage CreateSync(TaskDomainEvent domainEvent, string envelopeJson, DateTimeOffset now)
    {
        var message = new SyncOutboxMessage();
        Fill(message, domainEvent, envelopeJson, now);
        return message;
    }

    private static RabbitOutboxMessage CreateRabbit(TaskDomainEvent domainEvent, string envelopeJson, DateTimeOffset now)
    {
        var message = new RabbitOutboxMessage();
        Fill(message, domainEvent, envelopeJson, now);
        return message;
    }

    private static void Fill(OutboxMessage message, TaskDomainEvent domainEvent, string envelopeJson, DateTimeOffset now)
    {
        message.Id = Guid.NewGuid();
        message.EventId = domainEvent.EventId;
        message.PayloadJson = envelopeJson;
        message.EventType = domainEvent.EventType;
        message.OccurredAt = domainEvent.OccurredAt;
        message.ActorUserId = domainEvent.ActorUserId;
        message.ProjectId = domainEvent.ProjectId;
        message.TaskId = domainEvent.TaskId;
        message.ContractVersion = TaskEvent.CurrentContractVersion;
        message.Status = OutboxStatus.Pending;
        message.AttemptCount = 0;
        message.NextAttemptAt = now;
        message.CreatedAt = now;
    }
}
