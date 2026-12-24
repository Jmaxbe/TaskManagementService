using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Users;

namespace Tasks.Api.Controllers;

/// <summary>
/// System-administrator user management endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/admin/users")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly UserAdminService _users;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminUsersController"/> class.
    /// </summary>
    /// <param name="users"><see cref="UserAdminService"/>.</param>
    public AdminUsersController(UserAdminService users)
    {
        _users = users;
    }

    /// <summary>
    /// Creates a user and emails a temporary password.
    /// </summary>
    /// <param name="request"><see cref="CreateUserRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created user without the password.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(AdminUserResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AdminUserResponse>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _users.CreateAsync(request, cancellationToken).ConfigureAwait(false);
        return Created($"/api/v1/admin/users/{created.Id}", created);
    }

    /// <summary>
    /// Lists all users.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>User list.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AdminUserResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AdminUserResponse>>> List(CancellationToken cancellationToken)
    {
        var users = await _users.ListAsync(cancellationToken).ConfigureAwait(false);
        return Ok(users);
    }

    /// <summary>
    /// Returns one user by identifier.
    /// </summary>
    /// <param name="id">User identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The user.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AdminUserResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var user = await _users.GetAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(user);
    }

    /// <summary>
    /// Updates email, project-creation permission, or active state.
    /// </summary>
    /// <param name="id">User identifier.</param>
    /// <param name="request"><see cref="UpdateUserRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated user.</returns>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(AdminUserResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserResponse>> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _users.UpdateAsync(new UpdateUserCommand(id, request), cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// Issues a new temporary password and emails it.
    /// </summary>
    /// <param name="id">User identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpPost("{id:guid}/resend-invite")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResendInvite(Guid id, CancellationToken cancellationToken)
    {
        await _users.ResendInviteAsync(id, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
