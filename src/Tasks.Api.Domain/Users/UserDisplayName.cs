using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Domain.Users;

/// <summary>
/// Builds the public display name from FIO fields.
/// </summary>
public static class UserDisplayName
{
    /// <summary>
    /// Formats last name, first name, and optional middle name.
    /// </summary>
    /// <param name="user">User whose name is formatted.</param>
    /// <returns>Display name.</returns>
    public static string Format(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return string.IsNullOrWhiteSpace(user.MiddleName)
            ? $"{user.LastName} {user.FirstName}"
            : $"{user.LastName} {user.FirstName} {user.MiddleName}";
    }
}
