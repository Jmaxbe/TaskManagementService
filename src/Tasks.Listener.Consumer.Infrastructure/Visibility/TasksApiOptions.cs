namespace Tasks.Listener.Consumer.Infrastructure.Visibility;

/// <summary>
/// Tasks.Api HTTP client configuration.
/// </summary>
public sealed class TasksApiOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "TasksApi";

    /// <summary>
    /// Gets or sets the Tasks.Api base URL.
    /// </summary>
    public string BaseUrl { get; set; } = "http://localhost:5080";

    /// <summary>
    /// Gets or sets the Tasks.Api HTTP timeout in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 10;
}
