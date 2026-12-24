using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Projects;

namespace Tasks.Api.Controllers;

/// <summary>
/// Project membership endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/projects/{projectId:guid}/members")]
public sealed class ProjectMembersController : ControllerBase
{
    private readonly ProjectMemberService _members;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectMembersController"/> class.
    /// </summary>
    /// <param name="members"><see cref="ProjectMemberService"/>.</param>
    public ProjectMembersController(ProjectMemberService members)
    {
        _members = members;
    }

    /// <summary>
    /// Lists members of a visible live project.
    /// </summary>
    /// <param name="route"><see cref="ProjectRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Project members.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ProjectMemberResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProjectMemberResponse>>> List(
        [FromRoute] ProjectRoute route,
        CancellationToken cancellationToken)
    {
        var members = await _members.ListAsync(route.ProjectId, cancellationToken).ConfigureAwait(false);
        return Ok(members);
    }

    /// <summary>
    /// Adds a member with role Admin, Member, or Viewer.
    /// </summary>
    /// <param name="route"><see cref="ProjectRoute"/>.</param>
    /// <param name="request"><see cref="AddProjectMemberRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The added member.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ProjectMemberResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProjectMemberResponse>> Add(
        [FromRoute] ProjectRoute route,
        [FromBody] AddProjectMemberRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _members.AddAsync(new AddProjectMemberCommand(route.ProjectId, request), cancellationToken)
            .ConfigureAwait(false);
        return Created($"/api/v1/projects/{route.ProjectId}/members/{created.UserId}", created);
    }

    /// <summary>
    /// Changes a member role to Admin, Member, or Viewer.
    /// </summary>
    /// <param name="route"><see cref="ProjectMemberRoute"/>.</param>
    /// <param name="request"><see cref="UpdateProjectMemberRoleRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated member.</returns>
    [HttpPatch("{userId:guid}")]
    [ProducesResponseType(typeof(ProjectMemberResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProjectMemberResponse>> UpdateRole(
        [FromRoute] ProjectMemberRoute route,
        [FromBody] UpdateProjectMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _members.UpdateRoleAsync(
            new UpdateProjectMemberRoleCommand(route, request),
            cancellationToken).ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// Removes a member. The owner cannot be removed.
    /// </summary>
    /// <param name="route"><see cref="ProjectMemberRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpDelete("{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove([FromRoute] ProjectMemberRoute route, CancellationToken cancellationToken)
    {
        await _members.RemoveAsync(new RemoveProjectMemberCommand(route), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
