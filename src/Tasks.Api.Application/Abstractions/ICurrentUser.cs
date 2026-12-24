namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Authenticated caller for the current request.
/// </summary>
public interface ICurrentUser
{
    /// <summary>
    /// Gets a value indicating whether the request is authenticated.
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Gets the authenticated user identifier.
    /// </summary>
    Guid UserId { get; }
}
