using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Hosted worker that delivers <c>SyncOutbox</c> rows over HTTP only.
/// </summary>
public sealed class SyncOutboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventDeliveryOptions _options;
    private readonly ILogger<SyncOutboxWorker> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SyncOutboxWorker"/> class.
    /// </summary>
    /// <param name="scopeFactory"><see cref="IServiceScopeFactory"/>.</param>
    /// <param name="options"><see cref="EventDeliveryOptions"/>.</param>
    /// <param name="logger"><see cref="ILogger{SyncOutboxWorker}"/>.</param>
    public SyncOutboxWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<EventDeliveryOptions> options,
        ILogger<SyncOutboxWorker> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = TimeSpan.FromSeconds(Math.Max(1, _options.PollIntervalSeconds));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<SyncOutboxProcessor>();
                await processor.ProcessBatchAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "SyncOutbox worker iteration failed");
            }

            try
            {
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
