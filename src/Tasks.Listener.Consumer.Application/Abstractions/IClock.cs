namespace Tasks.Listener.Consumer.Application.Abstractions;

/// <summary>
/// UTC clock.
/// </summary>
public interface IClock
{
    /// <summary>
    /// Gets the current UTC timestamp.
    /// </summary>
    DateTimeOffset UtcNow { get; }
}
