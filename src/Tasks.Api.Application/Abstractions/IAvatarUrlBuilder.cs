namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Builds avatar URLs exposed by the API.
/// </summary>
public interface IAvatarUrlBuilder
{
    /// <summary>
    /// Builds the relative avatar URL for a user.
    /// </summary>
    /// <param name="userId">User identifier.</param>
    /// <returns>Relative URL such as <c>/api/v1/users/{id}/avatar</c>.</returns>
    string Build(Guid userId);
}
