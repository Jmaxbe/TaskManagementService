using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// No-op domain event sink. The events slice replaces this with outbox persistence.
/// </summary>
public sealed class NoOpTaskDomainEventSink : ITaskDomainEventSink
{
    /// <inheritdoc />
    public Task RecordAsync(TaskDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _ = cancellationToken;
        return Task.CompletedTask;
    }
}
