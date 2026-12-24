using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Persistence operations for task-create idempotency keys.
/// </summary>
public interface IIdempotencyKeyRepository
{
    /// <summary>
    /// Loads a key for a user.
    /// </summary>
    /// <param name="lookup"><see cref="IdempotencyKeyLookup"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The stored key, or <see langword="null"/>.</returns>
    Task<IdempotencyKey?> GetAsync(IdempotencyKeyLookup lookup, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a key.
    /// </summary>
    /// <param name="key"><see cref="IdempotencyKey"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the key is tracked.</returns>
    Task AddAsync(IdempotencyKey key, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a key.
    /// </summary>
    /// <param name="key"><see cref="IdempotencyKey"/>.</param>
    void Remove(IdempotencyKey key);

    /// <summary>
    /// Deletes keys whose expiry is at or before the given UTC timestamp.
    /// </summary>
    /// <param name="utcNow"><see cref="DateTimeOffset"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The number of deleted keys.</returns>
    Task<int> RemoveExpiredAsync(DateTimeOffset utcNow, CancellationToken cancellationToken);
}

/// <summary>
/// User and idempotency key lookup.
/// </summary>
/// <param name="UserId"><see cref="Guid"/>.</param>
/// <param name="Key">Idempotency key.</param>
public sealed record IdempotencyKeyLookup(Guid UserId, string Key);
