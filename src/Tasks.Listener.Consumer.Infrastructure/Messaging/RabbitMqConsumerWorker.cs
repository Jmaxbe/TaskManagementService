using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using BuildingBlocks.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Tasks.Listener.Consumer.Application.Events;
using Tasks.Listener.Consumer.Application.Exceptions;

namespace Tasks.Listener.Consumer.Infrastructure.Messaging;

/// <summary>
/// Hosted RabbitMQ consumer that persists events and deduplicates by event identifier.
/// </summary>
public sealed class RabbitMqConsumerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqConsumerWorker> _logger;
    private readonly ConcurrentDictionary<Guid, int> _retryAttempts = new();
    private IConnection? _connection;
    private IModel? _channel;

    /// <summary>
    /// Initializes a new instance of the <see cref="RabbitMqConsumerWorker"/> class.
    /// </summary>
    /// <param name="scopeFactory"><see cref="IServiceScopeFactory"/>.</param>
    /// <param name="options"><see cref="RabbitMqOptions"/>.</param>
    /// <param name="logger"><see cref="ILogger{RabbitMqConsumerWorker}"/>.</param>
    public RabbitMqConsumerWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConsumerWorker> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                StartConsuming(stoppingToken);
                await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "RabbitMQ consumer failed; retrying");
                DisposeBroker();
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        DisposeBroker();
        base.Dispose();
    }

    private void StartConsuming(CancellationToken stoppingToken)
    {
        DisposeBroker();
        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            DispatchConsumersAsync = true,
        };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(_options.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
        _channel.QueueDeclare(_options.Queue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_options.Queue, _options.Exchange, _options.RoutingKey);
        _channel.BasicQos(0, 10, false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, args) =>
        {
            await HandleAsync(args, stoppingToken).ConfigureAwait(false);
        };
        _channel.BasicConsume(_options.Queue, autoAck: false, consumer);
        _logger.LogInformation("RabbitMQ consumer started on queue {Queue}", _options.Queue);
    }

    private async Task HandleAsync(BasicDeliverEventArgs args, CancellationToken stoppingToken)
    {
        var channel = _channel;
        if (channel is null)
        {
            return;
        }

        TaskEventEnvelope? envelope;
        try
        {
            var json = Encoding.UTF8.GetString(args.Body.ToArray());
            envelope = JsonSerializer.Deserialize<TaskEventEnvelope>(json, JsonSerializerOptionsHelper.Default);
            if (envelope is null)
            {
                throw new JsonException("Event envelope was empty.");
            }
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or ArgumentException)
        {
            _logger.LogError(exception, "Poison RabbitMQ event was rejected without requeue");
            channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var ingest = scope.ServiceProvider.GetRequiredService<EventIngestService>();
            await ingest.IngestAsync(envelope, stoppingToken).ConfigureAwait(false);
            _retryAttempts.TryRemove(envelope.EventId, out _);
            channel.BasicAck(args.DeliveryTag, multiple: false);
        }
        catch (ValidationListenerException exception)
        {
            _logger.LogError(exception, "Unsupported event envelope was rejected without requeue");
            _retryAttempts.TryRemove(envelope.EventId, out _);
            channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Transient failure while consuming RabbitMQ event");
            var attempt = _retryAttempts.AddOrUpdate(envelope.EventId, 1, (_, current) => current + 1);
            var delay = ComputeRetryDelay(attempt);
            try
            {
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                channel.BasicNack(args.DeliveryTag, multiple: false, requeue: true);
                return;
            }

            channel.BasicNack(args.DeliveryTag, multiple: false, requeue: true);
        }
    }

    private TimeSpan ComputeRetryDelay(int attempt)
    {
        var baseSeconds = Math.Max(1, _options.ConsumerRetryDelaySeconds);
        var maxSeconds = Math.Max(baseSeconds, _options.ConsumerRetryMaxDelaySeconds);
        var exponent = Math.Min(attempt - 1, 8);
        var seconds = Math.Min(maxSeconds, baseSeconds * (1 << exponent));
        return TimeSpan.FromSeconds(seconds);
    }

    private void DisposeBroker()
    {
        try
        {
            _channel?.Dispose();
            _connection?.Dispose();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed to dispose RabbitMQ consumer resources");
        }

        _channel = null;
        _connection = null;
    }
}
