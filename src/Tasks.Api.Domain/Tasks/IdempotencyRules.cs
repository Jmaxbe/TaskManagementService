namespace Tasks.Api.Domain.Tasks;

/// <summary>
/// Rules for task-create idempotency keys.
/// </summary>
public static class IdempotencyRules
{
    /// <summary>
    /// How long a key is retained.
    /// </summary>
    public static readonly TimeSpan Retention = TimeSpan.FromHours(24);

    /// <summary>
    /// Maximum key length.
    /// </summary>
    public const int MaxKeyLength = 128;

    /// <summary>
    /// Header name required on task create.
    /// </summary>
    public const string HeaderName = "Idempotency-Key";

    /// <summary>
    /// Trims and validates an idempotency key.
    /// </summary>
    /// <param name="key">Raw header value.</param>
    /// <returns>Trimmed key.</returns>
    public static string RequireKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Idempotency-Key is required.", nameof(key));
        }

        var trimmed = key.Trim();
        if (trimmed.Length > MaxKeyLength)
        {
            throw new ArgumentException($"Idempotency-Key must be at most {MaxKeyLength} characters.", nameof(key));
        }

        return trimmed;
    }

    /// <summary>
    /// Determines whether a stored key is still within the retention window.
    /// </summary>
    /// <param name="expiresAt"><see cref="DateTimeOffset"/>.</param>
    /// <param name="utcNow"><see cref="DateTimeOffset"/>.</param>
    /// <returns><see langword="true"/> when the key is still valid.</returns>
    public static bool IsActive(DateTimeOffset expiresAt, DateTimeOffset utcNow)
    {
        return expiresAt > utcNow;
    }

    /// <summary>
    /// Computes the expiry timestamp for a newly stored key.
    /// </summary>
    /// <param name="createdAt"><see cref="DateTimeOffset"/>.</param>
    /// <returns>Expiry timestamp.</returns>
    public static DateTimeOffset ExpiresAt(DateTimeOffset createdAt)
    {
        return createdAt.Add(Retention);
    }

    /// <summary>
    /// Determines whether a replay matches the original create body.
    /// </summary>
    /// <param name="storedHash">Hash stored with the key.</param>
    /// <param name="requestHash">Hash of the current body.</param>
    /// <returns><see langword="true"/> when the hashes match.</returns>
    public static bool MatchesBody(string storedHash, string requestHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storedHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestHash);
        return string.Equals(storedHash, requestHash, StringComparison.Ordinal);
    }
}
