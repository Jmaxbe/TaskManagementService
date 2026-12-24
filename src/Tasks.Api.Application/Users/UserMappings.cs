using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Auth;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.Application.Users;

/// <summary>
/// Manual mapping from <see cref="User"/> to API responses.
/// </summary>
public static class UserMappings
{
    /// <summary>
    /// Maps a user to the current-user profile.
    /// </summary>
    /// <param name="user"><see cref="User"/>.</param>
    /// <param name="avatarUrls"><see cref="IAvatarUrlBuilder"/>.</param>
    /// <returns>Current-user response.</returns>
    public static CurrentUserResponse ToCurrentUser(User user, IAvatarUrlBuilder avatarUrls)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(avatarUrls);
        return new CurrentUserResponse(
            user.Id,
            user.Email,
            user.LastName,
            user.FirstName,
            user.MiddleName,
            UserDisplayName.Format(user),
            avatarUrls.Build(user.Id),
            user.MustChangePassword,
            user.CanCreateProjects,
            user.IsSystemAdmin);
    }

    /// <summary>
    /// Maps a user to the admin response.
    /// </summary>
    /// <param name="user"><see cref="User"/>.</param>
    /// <returns>Admin user response.</returns>
    public static AdminUserResponse ToAdminUser(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new AdminUserResponse(
            user.Id,
            user.Email,
            user.LastName,
            user.FirstName,
            user.MiddleName,
            UserDisplayName.Format(user),
            user.MustChangePassword,
            user.CanCreateProjects,
            user.IsSystemAdmin,
            user.IsActive,
            user.CreatedAt,
            user.UpdatedAt);
    }

    /// <summary>
    /// Maps a user to a lookup response.
    /// </summary>
    /// <param name="user"><see cref="User"/>.</param>
    /// <param name="avatarUrls"><see cref="IAvatarUrlBuilder"/>.</param>
    /// <returns>Lookup response.</returns>
    public static UserLookupResponse ToLookup(User user, IAvatarUrlBuilder avatarUrls)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(avatarUrls);
        return new UserLookupResponse(
            user.Id,
            user.Email,
            UserDisplayName.Format(user),
            avatarUrls.Build(user.Id));
    }

    /// <summary>
    /// Maps a user to a suggest item.
    /// </summary>
    /// <param name="user"><see cref="User"/>.</param>
    /// <param name="avatarUrls"><see cref="IAvatarUrlBuilder"/>.</param>
    /// <returns>Suggest item.</returns>
    public static UserSuggestItemResponse ToSuggestItem(User user, IAvatarUrlBuilder avatarUrls)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(avatarUrls);
        return new UserSuggestItemResponse(
            user.Id,
            user.Email,
            UserDisplayName.Format(user),
            avatarUrls.Build(user.Id));
    }
}
