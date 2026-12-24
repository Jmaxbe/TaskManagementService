using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Avatars;
using Tasks.Api.Application.Users;

namespace Tasks.Api.Controllers;

/// <summary>
/// User lookup, autocomplete, and avatar streaming.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/users")]
public sealed class UsersController : ControllerBase
{
    private readonly UserQueryService _users;
    private readonly AvatarService _avatars;

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersController"/> class.
    /// </summary>
    /// <param name="users"><see cref="UserQueryService"/>.</param>
    /// <param name="avatars"><see cref="AvatarService"/>.</param>
    public UsersController(UserQueryService users, AvatarService avatars)
    {
        _users = users;
        _avatars = avatars;
    }

    /// <summary>
    /// Finds an active user by email.
    /// </summary>
    /// <param name="email">Exact email address.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Matching user.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(UserLookupResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserLookupResponse>> GetByEmail(
        [FromQuery] string? email,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetByEmailAsync(email, cancellationToken).ConfigureAwait(false);
        return Ok(user);
    }

    /// <summary>
    /// Suggests active users by email or name.
    /// </summary>
    /// <param name="q">Search term of at least two characters.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>At most 10 matches.</returns>
    [HttpGet("suggest")]
    [ProducesResponseType(typeof(IEnumerable<UserSuggestItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<UserSuggestItemResponse>>> Suggest(
        [FromQuery] string? q,
        CancellationToken cancellationToken)
    {
        var users = await _users.SuggestAsync(q, cancellationToken).ConfigureAwait(false);
        return Ok(users);
    }

    /// <summary>
    /// Streams the user's custom avatar or generated identicon.
    /// </summary>
    /// <param name="id">User identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Image bytes.</returns>
    [HttpGet("{id:guid}/avatar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvatar(Guid id, CancellationToken cancellationToken)
    {
        var avatar = await _avatars.GetAsync(id, cancellationToken).ConfigureAwait(false);
        return File(avatar.Content, avatar.ContentType);
    }

    /// <summary>
    /// Uploads a custom avatar for the owner or, when the caller is <c>SystemAdmin</c>, another user.
    /// </summary>
    /// <param name="id">Target user identifier.</param>
    /// <param name="file"><see cref="IFormFile"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpPut("{id:guid}/avatar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UploadAvatar(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        var content = Array.Empty<byte>();
        if (file is not null && file.Length > 0)
        {
            await using var stream = file.OpenReadStream();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            content = buffer.ToArray();
        }

        await _avatars.UploadForUserAsync(
            new UploadUserAvatarCommand(id, new UploadAvatarRequest(content, file?.ContentType, file?.FileName)),
            cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Restores the identicon for the owner or, when the caller is <c>SystemAdmin</c>, another user.
    /// </summary>
    /// <param name="id">Target user identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpDelete("{id:guid}/avatar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAvatar(Guid id, CancellationToken cancellationToken)
    {
        await _avatars.DeleteForUserAsync(id, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
