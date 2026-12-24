using Tasks.Listener.Consumer.Application.Abstractions;

namespace Tasks.Listener.Consumer.Infrastructure.Time;

/// <summary>
/// System UTC clock.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
