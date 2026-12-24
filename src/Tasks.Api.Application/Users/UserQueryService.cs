using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Application.Security;

namespace Tasks.Api.Application.Users;

/// <summary>
/// Authenticated user lookup and autocomplete.
/// </summary>
public sealed class UserQueryService
{
    /// <summary>
    /// Minimum suggest query length.
    /// </summary>
    public const int MinimumSuggestLength = 2;

    /// <summary>
    /// Maximum suggest results.
    /// </summary>
    public const int SuggestLimit = 10;

    private readonly IUserRepository _users;
    private readonly IAvatarUrlBuilder _avatarUrls;
    private readonly UserAccessService _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserQueryService"/> class.
    /// </summary>
    /// <param name="users"><see cref="IUserRepository"/>.</param>
    /// <param name="avatarUrls"><see cref="IAvatarUrlBuilder"/>.</param>
    /// <param name="access"><see cref="UserAccessService"/>.</param>
    public UserQueryService(IUserRepository users, IAvatarUrlBuilder avatarUrls, UserAccessService access)
    {
        _users = users;
        _avatarUrls = avatarUrls;
        _access = access;
    }

    /// <summary>
    /// Finds an active user by exact email.
    /// </summary>
    /// <param name="email">Email query.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Matching user.</returns>
    public async Task<UserLookupResponse> GetByEmailAsync(string? email, CancellationToken cancellationToken)
    {
        await EnsureAuthenticatedAsync(cancellationToken).ConfigureAwait(false);
        var normalized = UserInputValidator.RequireEmail(email);
        var user = await _users.GetByEmailAsync(normalized, cancellationToken).ConfigureAwait(false);
        if (user is null || !user.IsActive)
        {
            throw new NotFoundAppException("User was not found.");
        }

        return UserMappings.ToLookup(user, _avatarUrls);
    }

    /// <summary>
    /// Suggests active users by email or name.
    /// </summary>
    /// <param name="query">Search term.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>At most 10 matches.</returns>
    public async Task<IEnumerable<UserSuggestItemResponse>> SuggestAsync(string? query, CancellationToken cancellationToken)
    {
        await EnsureAuthenticatedAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < MinimumSuggestLength)
        {
            throw new ValidationAppException("q", $"Query must be at least {MinimumSuggestLength} characters.");
        }

        var users = await _users.SuggestAsync(
            new UserSuggestQuery(query.Trim(), SuggestLimit),
            cancellationToken).ConfigureAwait(false);
        return users.Select(user => UserMappings.ToSuggestItem(user, _avatarUrls)).ToList();
    }

    private Task EnsureAuthenticatedAsync(CancellationToken cancellationToken)
    {
        return _access.EnsureAccessAsync(
            new HttpRequestPath("GET", "/api/v1/users"),
            cancellationToken);
    }
}
