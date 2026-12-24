namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Outbox worker and HTTP listener delivery configuration.
/// </summary>
public sealed class EventDeliveryOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "EventDelivery";

    /// <summary>
    /// Gets or sets a value indicating whether outbox workers run.
    /// </summary>
    public bool WorkersEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the worker poll interval in seconds.
    /// </summary>
    public int PollIntervalSeconds { get; set; } = 2;

    /// <summary>
    /// Gets or sets the maximum rows processed per iteration.
    /// </summary>
    public int BatchSize { get; set; } = 20;

    /// <summary>
    /// Gets or sets the HTTP listener base URL.
    /// </summary>
    public string HttpListenerBaseUrl { get; set; } = "http://localhost:5081";

    /// <summary>
    /// Gets or sets the HTTP listener ingest path.
    /// </summary>
    public string HttpListenerIngestPath { get; set; } = "/api/v1/events";

    /// <summary>
    /// Gets or sets the service JWT lifetime in minutes.
    /// </summary>
    public int ServiceTokenMinutes { get; set; } = 5;

    /// <summary>
    /// Gets or sets consecutive HTTP failures that open the circuit.
    /// </summary>
    public int CircuitBreakerFailures { get; set; } = 5;

    /// <summary>
    /// Gets or sets the circuit break duration in seconds.
    /// </summary>
    public int CircuitBreakerBreakSeconds { get; set; } = 30;

    /// <summary>
    /// Gets or sets the HTTP client timeout in seconds.
    /// </summary>
    public int HttpTimeoutSeconds { get; set; } = 10;
}
