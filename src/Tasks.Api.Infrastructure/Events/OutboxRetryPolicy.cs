namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Exponential backoff and terminal failure rules for outbox delivery.
/// </summary>
public static class OutboxRetryPolicy
{
    /// <summary>
    /// Maximum delivery attempts before a row is marked failed.
    /// </summary>
    public const int MaxAttempts = 10;

    /// <summary>
    /// Computes the delay before the next attempt after a failure.
    /// </summary>
    /// <param name="attemptCount">Attempts already performed, including the failed one.</param>
    /// <returns>Backoff delay.</returns>
    public static TimeSpan DelayAfter(int attemptCount)
    {
        if (attemptCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(attemptCount), "Attempt count must be at least 1.");
        }

        var seconds = Math.Pow(2, Math.Min(attemptCount, 6));
        return TimeSpan.FromSeconds(seconds);
    }

    /// <summary>
    /// Determines whether the row has exhausted retries.
    /// </summary>
    /// <param name="attemptCount">Attempts already performed.</param>
    /// <returns><see langword="true"/> when the row must be marked failed.</returns>
    public static bool IsExhausted(int attemptCount)
    {
        return attemptCount >= MaxAttempts;
    }
}
