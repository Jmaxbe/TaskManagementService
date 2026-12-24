using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Publishes event envelopes to RabbitMQ with publisher confirms.
/// </summary>
public sealed class RabbitMqPublisher : IDisposable
{
    private static readonly TimeSpan ConfirmTimeout = TimeSpan.FromSeconds(10);

    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly object _gate = new();
    private IConnection? _connection;
    private IModel? _channel;

    /// <summary>
    /// Initializes a new instance of the <see cref="RabbitMqPublisher"/> class.
    /// </summary>
    /// <param name="options"><see cref="RabbitMqOptions"/>.</param>
    /// <param name="logger"><see cref="ILogger{RabbitMqPublisher}"/>.</param>
    public RabbitMqPublisher(IOptions<RabbitMqOptions> options, ILogger<RabbitMqPublisher> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Publishes a serialized event envelope and waits for a broker confirm.
    /// </summary>
    /// <param name="payloadJson">Serialized event envelope.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the broker confirms the message.</returns>
    public Task PublishAsync(string payloadJson, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadJson);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            EnsureChannel();
            var body = Encoding.UTF8.GetBytes(payloadJson);
            var properties = _channel!.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = "application/json";
            _channel.BasicPublish(_options.Exchange, _options.RoutingKey, properties, body);
            if (!_channel.WaitForConfirms(ConfirmTimeout))
            {
                throw new InvalidOperationException("RabbitMQ publisher confirm timed out or was nacked.");
            }
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _channel?.Dispose();
            _connection?.Dispose();
            _channel = null;
            _connection = null;
        }
    }

    private void EnsureChannel()
    {
        if (_channel is { IsOpen: true })
        {
            return;
        }

        _channel?.Dispose();
        _connection?.Dispose();

        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            DispatchConsumersAsync = false,
        };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ConfirmSelect();
        _channel.ExchangeDeclare(_options.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
        _channel.QueueDeclare(_options.Queue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_options.Queue, _options.Exchange, _options.RoutingKey);
        _logger.LogInformation("RabbitMQ publisher connected to {Host}:{Port}", _options.Host, _options.Port);
    }
}
