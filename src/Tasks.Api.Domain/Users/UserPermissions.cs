using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Domain.Users;

/// <summary>
/// Permission checks for user administration and avatar changes.
/// </summary>
public static class UserPermissions
{
    /// <summary>
    /// Determines whether the actor may call admin user APIs.
    /// </summary>
    /// <param name="actor"><see cref="User"/>.</param>
    /// <returns><see langword="true"/> when the actor is an active system administrator.</returns>
    public static bool CanAdministerUsers(User actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return actor.IsActive && actor.IsSystemAdmin;
    }

    /// <summary>
    /// Determines whether the actor may replace or delete the target user's avatar.
    /// </summary>
    /// <param name="actor"><see cref="User"/>.</param>
    /// <param name="targetUserId"><see cref="Guid"/>.</param>
    /// <returns><see langword="true"/> when the actor owns the avatar or is a system administrator.</returns>
    public static bool CanChangeAvatar(User actor, Guid targetUserId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return actor.IsActive && (actor.Id == targetUserId || actor.IsSystemAdmin);
    }
}
