namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Stored idempotency key for task create. Unique per user and retained for 24 hours.
/// </summary>
public sealed class IdempotencyKey
{
    /// <summary>
    /// Gets or sets the row identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the user who sent the key.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the client-supplied key.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the hash of the create body.
    /// </summary>
    public string RequestHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the task created for this key.
    /// </summary>
    public Guid TaskId { get; set; }

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC expiry timestamp.
    /// </summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets the user.
    /// </summary>
    public User User { get; set; } = null!;

    /// <summary>
    /// Gets or sets the created task.
    /// </summary>
    public TaskItem Task { get; set; } = null!;
}
