using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Projects;

namespace Tasks.Api.Controllers;

/// <summary>
/// Project create, list, update, soft delete, and restore endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/projects")]
public sealed class ProjectsController : ControllerBase
{
    private readonly ProjectService _projects;
    private readonly ProjectMemberService _members;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectsController"/> class.
    /// </summary>
    /// <param name="projects"><see cref="ProjectService"/>.</param>
    /// <param name="members"><see cref="ProjectMemberService"/>.</param>
    public ProjectsController(ProjectService projects, ProjectMemberService members)
    {
        _projects = projects;
        _members = members;
    }

    /// <summary>
    /// Creates a project. The caller becomes owner and a default Task type is created.
    /// </summary>
    /// <param name="request"><see cref="CreateProjectRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created project.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProjectResponse>> Create(
        [FromBody] CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _projects.CreateAsync(request, cancellationToken).ConfigureAwait(false);
        return Created($"/api/v1/projects/{created.Id}", created);
    }

    /// <summary>
    /// Lists live projects. Members see their projects; a system administrator sees all.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Visible live projects.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ProjectResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProjectResponse>>> List(CancellationToken cancellationToken)
    {
        var projects = await _projects.ListAsync(cancellationToken).ConfigureAwait(false);
        return Ok(projects);
    }

    /// <summary>
    /// Returns a live project visible to the caller.
    /// </summary>
    /// <param name="id">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The project.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProjectResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var project = await _projects.GetAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(project);
    }

    /// <summary>
    /// Updates a live project's name.
    /// </summary>
    /// <param name="id">Project identifier.</param>
    /// <param name="request"><see cref="UpdateProjectRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated project.</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProjectResponse>> Update(
        Guid id,
        [FromBody] UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _projects.UpdateAsync(new UpdateProjectCommand(id, request), cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// Soft-deletes a project. Only the owner may delete it.
    /// </summary>
    /// <param name="id">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _projects.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Restores a soft-deleted project.
    /// </summary>
    /// <param name="id">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The restored project.</returns>
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProjectResponse>> Restore(Guid id, CancellationToken cancellationToken)
    {
        var restored = await _projects.RestoreAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(restored);
    }

    /// <summary>
    /// Transfers ownership to an existing member. The previous owner becomes an admin.
    /// </summary>
    /// <param name="id">Project identifier.</param>
    /// <param name="request"><see cref="TransferProjectOwnershipRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The new owner membership.</returns>
    [HttpPost("{id:guid}/owner")]
    [ProducesResponseType(typeof(ProjectMemberResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProjectMemberResponse>> TransferOwnership(
        Guid id,
        [FromBody] TransferProjectOwnershipRequest request,
        CancellationToken cancellationToken)
    {
        var owner = await _members.TransferOwnershipAsync(
            new TransferProjectOwnershipCommand(id, request),
            cancellationToken).ConfigureAwait(false);
        return Ok(owner);
    }
}
