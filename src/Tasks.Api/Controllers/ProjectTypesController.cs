using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Projects;

namespace Tasks.Api.Controllers;

/// <summary>
/// Project task type and workflow endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/projects/{projectId:guid}/types")]
public sealed class ProjectTypesController : ControllerBase
{
    private readonly TaskTypeService _types;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectTypesController"/> class.
    /// </summary>
    /// <param name="types"><see cref="TaskTypeService"/>.</param>
    public ProjectTypesController(TaskTypeService types)
    {
        _types = types;
    }

    /// <summary>
    /// Lists types of a visible live project.
    /// </summary>
    /// <param name="route"><see cref="ProjectRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Types with statuses and transitions.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TaskTypeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TaskTypeResponse>>> List(
        [FromRoute] ProjectRoute route,
        CancellationToken cancellationToken)
    {
        var types = await _types.ListAsync(route.ProjectId, cancellationToken).ConfigureAwait(false);
        return Ok(types);
    }

    /// <summary>
    /// Creates a type and copies the default workflow into it.
    /// </summary>
    /// <param name="route"><see cref="ProjectRoute"/>.</param>
    /// <param name="request"><see cref="CreateTaskTypeRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created type.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(TaskTypeResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TaskTypeResponse>> Create(
        [FromRoute] ProjectRoute route,
        [FromBody] CreateTaskTypeRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _types.CreateAsync(new CreateTaskTypeCommand(route.ProjectId, request), cancellationToken)
            .ConfigureAwait(false);
        return Created($"/api/v1/projects/{route.ProjectId}/types/{created.Id}", created);
    }

    /// <summary>
    /// Returns a type with statuses and transitions.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The type.</returns>
    [HttpGet("{typeId:guid}")]
    [ProducesResponseType(typeof(TaskTypeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskTypeResponse>> Get(
        [FromRoute] TaskTypeRoute route,
        CancellationToken cancellationToken)
    {
        var taskType = await _types.GetAsync(route, cancellationToken).ConfigureAwait(false);
        return Ok(taskType);
    }

    /// <summary>
    /// Updates a type name, description, or active flag.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="request"><see cref="UpdateTaskTypeRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated type.</returns>
    [HttpPut("{typeId:guid}")]
    [ProducesResponseType(typeof(TaskTypeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskTypeResponse>> Update(
        [FromRoute] TaskTypeRoute route,
        [FromBody] UpdateTaskTypeRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _types.UpdateAsync(new UpdateTaskTypeCommand(route, request), cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// Deletes a type that has no live tasks.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpDelete("{typeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete([FromRoute] TaskTypeRoute route, CancellationToken cancellationToken)
    {
        await _types.DeleteAsync(route, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Lists statuses of a type.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Type statuses.</returns>
    [HttpGet("{typeId:guid}/statuses")]
    [ProducesResponseType(typeof(IEnumerable<TaskTypeStatusResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TaskTypeStatusResponse>>> ListStatuses(
        [FromRoute] TaskTypeRoute route,
        CancellationToken cancellationToken)
    {
        var statuses = await _types.ListStatusesAsync(route, cancellationToken).ConfigureAwait(false);
        return Ok(statuses);
    }

    /// <summary>
    /// Adds a status to a type.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="request"><see cref="CreateTaskTypeStatusRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created status.</returns>
    [HttpPost("{typeId:guid}/statuses")]
    [ProducesResponseType(typeof(TaskTypeStatusResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TaskTypeStatusResponse>> CreateStatus(
        [FromRoute] TaskTypeRoute route,
        [FromBody] CreateTaskTypeStatusRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _types.CreateStatusAsync(new CreateTaskTypeStatusCommand(route, request), cancellationToken)
            .ConfigureAwait(false);
        return Created(
            $"/api/v1/projects/{route.ProjectId}/types/{route.TypeId}/statuses/{created.StatusId}",
            created);
    }

    /// <summary>
    /// Updates a status.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeStatusRoute"/>.</param>
    /// <param name="request"><see cref="UpdateTaskTypeStatusRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated status.</returns>
    [HttpPut("{typeId:guid}/statuses/{statusId:guid}")]
    [ProducesResponseType(typeof(TaskTypeStatusResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskTypeStatusResponse>> UpdateStatus(
        [FromRoute] TaskTypeStatusRoute route,
        [FromBody] UpdateTaskTypeStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _types.UpdateStatusAsync(new UpdateTaskTypeStatusCommand(route, request), cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// Deletes a status that has no live tasks.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeStatusRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpDelete("{typeId:guid}/statuses/{statusId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteStatus(
        [FromRoute] TaskTypeStatusRoute route,
        CancellationToken cancellationToken)
    {
        await _types.DeleteStatusAsync(route, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Lists allowed transitions of a type.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Allowed transitions.</returns>
    [HttpGet("{typeId:guid}/transitions")]
    [ProducesResponseType(typeof(IEnumerable<TaskTypeTransitionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TaskTypeTransitionResponse>>> ListTransitions(
        [FromRoute] TaskTypeRoute route,
        CancellationToken cancellationToken)
    {
        var transitions = await _types.ListTransitionsAsync(route, cancellationToken).ConfigureAwait(false);
        return Ok(transitions);
    }

    /// <summary>
    /// Replaces the transition set of a type.
    /// </summary>
    /// <param name="route"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="request"><see cref="ReplaceTaskTypeTransitionsRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The stored transitions.</returns>
    [HttpPut("{typeId:guid}/transitions")]
    [ProducesResponseType(typeof(IEnumerable<TaskTypeTransitionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TaskTypeTransitionResponse>>> ReplaceTransitions(
        [FromRoute] TaskTypeRoute route,
        [FromBody] ReplaceTaskTypeTransitionsRequest request,
        CancellationToken cancellationToken)
    {
        var transitions = await _types.ReplaceTransitionsAsync(
            new ReplaceTaskTypeTransitionsCommand(route, request),
            cancellationToken).ConfigureAwait(false);
        return Ok(transitions);
    }
}
