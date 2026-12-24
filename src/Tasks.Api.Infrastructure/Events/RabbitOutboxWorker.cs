using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Hosted worker that publishes <c>RabbitOutbox</c> rows to RabbitMQ only.
/// </summary>
public sealed class RabbitOutboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventDeliveryOptions _options;
    private readonly ILogger<RabbitOutboxWorker> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RabbitOutboxWorker"/> class.
    /// </summary>
    /// <param name="scopeFactory"><see cref="IServiceScopeFactory"/>.</param>
    /// <param name="options"><see cref="EventDeliveryOptions"/>.</param>
    /// <param name="logger"><see cref="ILogger{RabbitOutboxWorker}"/>.</param>
    public RabbitOutboxWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<EventDeliveryOptions> options,
        ILogger<RabbitOutboxWorker> logger)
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
                var processor = scope.ServiceProvider.GetRequiredService<RabbitOutboxProcessor>();
                await processor.ProcessBatchAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "RabbitOutbox worker iteration failed");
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
