using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Infrastructure.Persistence;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Delivers pending <c>SyncOutbox</c> rows to the HTTP listener.
/// </summary>
public sealed class SyncOutboxProcessor
{
    private readonly TasksDbContext _dbContext;
    private readonly HttpListenerClient _client;
    private readonly IClock _clock;
    private readonly EventDeliveryOptions _options;
    private readonly ILogger<SyncOutboxProcessor> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SyncOutboxProcessor"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    /// <param name="client"><see cref="HttpListenerClient"/>.</param>
    /// <param name="clock"><see cref="IClock"/>.</param>
    /// <param name="options"><see cref="EventDeliveryOptions"/>.</param>
    /// <param name="logger"><see cref="ILogger{SyncOutboxProcessor}"/>.</param>
    public SyncOutboxProcessor(
        TasksDbContext dbContext,
        HttpListenerClient client,
        IClock clock,
        IOptions<EventDeliveryOptions> options,
        ILogger<SyncOutboxProcessor> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _dbContext = dbContext;
        _client = client;
        _clock = clock;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Processes one batch of pending HTTP outbox rows.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the batch finishes.</returns>
    public async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var batch = await _dbContext.SyncOutbox
            .Where(message => message.Status == OutboxStatus.Pending && message.NextAttemptAt <= now)
            .OrderBy(message => message.CreatedAt)
            .Take(_options.BatchSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        for (var index = 0; index < batch.Count; index++)
        {
            var circuitOpen = await DeliverAsync(batch[index], cancellationToken).ConfigureAwait(false);
            if (!circuitOpen)
            {
                continue;
            }

            DeferRemaining(batch, index);
            break;
        }

        if (batch.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<bool> DeliverAsync(SyncOutboxMessage message, CancellationToken cancellationToken)
    {
        var kind = await _client.SendAsync(message.PayloadJson, cancellationToken).ConfigureAwait(false);
        if (kind == HttpDeliveryKind.Success)
        {
            message.Status = OutboxStatus.Processed;
            message.ProcessedAt = _clock.UtcNow;
            message.LastError = null;
            return false;
        }

        if (kind == HttpDeliveryKind.CircuitOpen)
        {
            return true;
        }

        var error = kind == HttpDeliveryKind.ContractError
            ? "HTTP listener returned a 4xx contract error."
            : "HTTP listener delivery failed.";
        OutboxAttempt.RegisterFailure(new OutboxFailure(message, error, _clock.UtcNow, _logger, "SyncOutbox"));
        return false;
    }

    private void DeferRemaining(List<SyncOutboxMessage> batch, int startIndex)
    {
        var nextAttemptAt = _clock.UtcNow.AddSeconds(Math.Max(1, _options.CircuitBreakerBreakSeconds));
        for (var index = startIndex; index < batch.Count; index++)
        {
            OutboxAttempt.Defer(
                new OutboxDeferral(
                    batch[index],
                    "HTTP listener circuit is open.",
                    nextAttemptAt,
                    _logger,
                    "SyncOutbox"));
        }
    }
}
