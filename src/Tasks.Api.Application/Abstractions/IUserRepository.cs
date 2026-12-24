using Tasks.Api.Application.Users;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Persistence operations for users.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Loads a user by identifier.
    /// </summary>
    /// <param name="id"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The user, or <see langword="null"/>.</returns>
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a user by email, case-insensitive.
    /// </summary>
    /// <param name="email">Email address.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The user, or <see langword="null"/>.</returns>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// Determines whether a system administrator already exists.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when at least one system administrator exists.</returns>
    Task<bool> AnySystemAdminAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Counts active system administrators.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The number of active system administrators.</returns>
    Task<int> CountActiveSystemAdminsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Removes a user. Used to compensate a failed invitation after commit.
    /// </summary>
    /// <param name="user"><see cref="User"/>.</param>
    void Remove(User user);

    /// <summary>
    /// Lists all users ordered by email.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>All users.</returns>
    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Suggests active users matching the query.
    /// </summary>
    /// <param name="query"><see cref="UserSuggestQuery"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Matching users, at most the requested limit.</returns>
    Task<IReadOnlyList<User>> SuggestAsync(UserSuggestQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a new user.
    /// </summary>
    /// <param name="user"><see cref="User"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the user is tracked.</returns>
    Task AddAsync(User user, CancellationToken cancellationToken);

    /// <summary>
    /// Loads users by identifier.
    /// </summary>
    /// <param name="ids"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Matching users.</returns>
    Task<IReadOnlyList<User>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}
