using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Avatars;

/// <summary>
/// Builds relative avatar URLs served by the API.
/// </summary>
public sealed class RelativeAvatarUrlBuilder : IAvatarUrlBuilder
{
    /// <inheritdoc />
    public string Build(Guid userId) => $"/api/v1/users/{userId}/avatar";
}
