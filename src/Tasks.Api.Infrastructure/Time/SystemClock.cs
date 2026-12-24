using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Time;

/// <summary>
/// System UTC clock.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
