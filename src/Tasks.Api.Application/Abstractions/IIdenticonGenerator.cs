namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Generates a deterministic identicon from a user identifier.
/// </summary>
public interface IIdenticonGenerator
{
    /// <summary>
    /// Renders a PNG identicon for the user.
    /// </summary>
    /// <param name="userId"><see cref="Guid"/>.</param>
    /// <returns>PNG bytes.</returns>
    byte[] GeneratePng(Guid userId);
}
