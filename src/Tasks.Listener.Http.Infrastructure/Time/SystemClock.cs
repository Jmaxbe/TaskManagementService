using Tasks.Listener.Http.Application.Abstractions;

namespace Tasks.Listener.Http.Infrastructure.Time;

/// <summary>
/// System UTC clock.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
