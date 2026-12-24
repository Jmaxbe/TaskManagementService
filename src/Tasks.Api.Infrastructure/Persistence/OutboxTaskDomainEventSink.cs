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
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    /// <param name="clock"><see cref="IClock"/>.</param>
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

        var fill = new OutboxFill(domainEvent, envelopeJson, now);
        _dbContext.SyncOutbox.Add(CreateSync(fill));
        _dbContext.RabbitOutbox.Add(CreateRabbit(fill));
        return Task.CompletedTask;
    }

    private static SyncOutboxMessage CreateSync(OutboxFill fill)
    {
        var message = new SyncOutboxMessage();
        Fill(new OutboxMessageFill(message, fill));
        return message;
    }

    private static RabbitOutboxMessage CreateRabbit(OutboxFill fill)
    {
        var message = new RabbitOutboxMessage();
        Fill(new OutboxMessageFill(message, fill));
        return message;
    }

    private static void Fill(OutboxMessageFill fill)
    {
        var message = fill.Message;
        var domainEvent = fill.Source.DomainEvent;
        message.Id = Guid.NewGuid();
        message.EventId = domainEvent.EventId;
        message.PayloadJson = fill.Source.EnvelopeJson;
        message.EventType = domainEvent.EventType;
        message.OccurredAt = domainEvent.OccurredAt;
        message.ActorUserId = domainEvent.ActorUserId;
        message.ProjectId = domainEvent.ProjectId;
        message.TaskId = domainEvent.TaskId;
        message.ContractVersion = TaskEvent.CurrentContractVersion;
        message.Status = OutboxStatus.Pending;
        message.AttemptCount = 0;
        message.NextAttemptAt = fill.Source.Now;
        message.CreatedAt = fill.Source.Now;
    }
}

internal sealed record OutboxFill(TaskDomainEvent DomainEvent, string EnvelopeJson, DateTimeOffset Now);

internal sealed record OutboxMessageFill(OutboxMessage Message, OutboxFill Source);
