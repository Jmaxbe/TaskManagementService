namespace Tasks.Listener.Consumer.Infrastructure.Messaging;

/// <summary>
/// RabbitMQ connection and topology configuration.
/// </summary>
public sealed class RabbitMqOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "RabbitMq";

    /// <summary>
    /// Gets or sets the broker host.
    /// </summary>
    public string Host { get; set; } = "localhost";

    /// <summary>
    /// Gets or sets the broker port.
    /// </summary>
    public int Port { get; set; } = 5672;

    /// <summary>
    /// Gets or sets the user name.
    /// </summary>
    public string UserName { get; set; } = "tasks";

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    public string Password { get; set; } = "tasks";

    /// <summary>
    /// Gets or sets the virtual host.
    /// </summary>
    public string VirtualHost { get; set; } = "/";

    /// <summary>
    /// Gets or sets the topic exchange name.
    /// </summary>
    public string Exchange { get; set; } = "task.events";

    /// <summary>
    /// Gets or sets the consumer queue name.
    /// </summary>
    public string Queue { get; set; } = "listener.consumer.events";

    /// <summary>
    /// Gets or sets the routing key binding.
    /// </summary>
    public string RoutingKey { get; set; } = "task.event";

    /// <summary>
    /// Gets or sets the initial delay in seconds before requeueing a transient failure.
    /// </summary>
    public int ConsumerRetryDelaySeconds { get; set; } = 2;

    /// <summary>
    /// Gets or sets the maximum delay in seconds before requeueing a transient failure.
    /// </summary>
    public int ConsumerRetryMaxDelaySeconds { get; set; } = 30;
}
