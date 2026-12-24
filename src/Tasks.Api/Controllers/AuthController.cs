using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Avatars;

namespace Tasks.Api.Controllers;

/// <summary>
/// Authentication and current-user endpoints.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly AvatarService _avatars;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthController"/> class.
    /// </summary>
    /// <param name="auth"><see cref="AuthService"/>.</param>
    /// <param name="avatars"><see cref="AvatarService"/>.</param>
    public AuthController(AuthService auth, AvatarService avatars)
    {
        _auth = auth;
        _avatars = avatars;
    }

    /// <summary>
    /// Authenticates with email and password.
    /// </summary>
    /// <param name="request"><see cref="LoginRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Access and refresh tokens.</returns>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokensResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthTokensResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var tokens = await _auth.LoginAsync(request, cancellationToken).ConfigureAwait(false);
        return Ok(tokens);
    }

    /// <summary>
    /// Rotates a refresh token and issues a new token pair.
    /// </summary>
    /// <param name="request"><see cref="RefreshRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>New access and refresh tokens.</returns>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokensResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthTokensResponse>> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken)
    {
        var tokens = await _auth.RefreshAsync(request, cancellationToken).ConfigureAwait(false);
        return Ok(tokens);
    }

    /// <summary>
    /// Revokes the supplied refresh token.
    /// </summary>
    /// <param name="request"><see cref="LogoutRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken cancellationToken)
    {
        await _auth.LogoutAsync(request, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Returns the authenticated user's profile.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Current-user profile.</returns>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken cancellationToken)
    {
        var me = await _auth.GetMeAsync(cancellationToken).ConfigureAwait(false);
        return Ok(me);
    }

    /// <summary>
    /// Changes the authenticated user's password.
    /// </summary>
    /// <param name="request"><see cref="ChangePasswordRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _auth.ChangePasswordAsync(request, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Uploads a custom avatar for the current user.
    /// </summary>
    /// <param name="file"><see cref="IFormFile"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpPut("me/avatar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UploadAvatar(IFormFile file, CancellationToken cancellationToken)
    {
        var content = Array.Empty<byte>();
        if (file is not null && file.Length > 0)
        {
            await using var stream = file.OpenReadStream();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            content = buffer.ToArray();
        }

        await _avatars.UploadMineAsync(
            new UploadAvatarRequest(content, file?.ContentType, file?.FileName),
            cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Restores the current user's identicon.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpDelete("me/avatar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken)
    {
        await _avatars.DeleteMineAsync(cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
