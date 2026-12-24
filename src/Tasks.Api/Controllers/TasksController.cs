using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Tasks;
using Tasks.Api.Domain.Tasks;

namespace Tasks.Api.Controllers;

/// <summary>
/// Task list, card, create, update, status, assignment, soft delete, and restore endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/tasks")]
public sealed class TasksController : ControllerBase
{
    private readonly TaskService _tasks;
    private readonly TaskAccessService _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="TasksController"/> class.
    /// </summary>
    /// <param name="tasks"><see cref="TaskService"/>.</param>
    /// <param name="access"><see cref="TaskAccessService"/>.</param>
    public TasksController(TaskService tasks, TaskAccessService access)
    {
        _tasks = tasks;
        _access = access;
    }

    /// <summary>
    /// Lists live tasks visible to the caller.
    /// </summary>
    /// <param name="request"><see cref="TaskListRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Paginated or grouped compact task items.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(TaskListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskListResponse>> List(
        [FromQuery] TaskListRequest request,
        CancellationToken cancellationToken)
    {
        var list = await _tasks.ListAsync(request, cancellationToken).ConfigureAwait(false);
        return Ok(list);
    }

    /// <summary>
    /// Returns whether the caller may currently access the task, including a restorable deleted task.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content when the task is visible; otherwise 404.</returns>
    [HttpGet("{id:guid}/visibility")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Visibility(Guid id, CancellationToken cancellationToken)
    {
        var visible = await _access.CanAccessTaskAsync(id, cancellationToken).ConfigureAwait(false);
        return visible ? NoContent() : NotFound();
    }

    /// <summary>
    /// Returns the subset of task identifiers the caller may currently access.
    /// </summary>
    /// <param name="request"><see cref="TaskVisibilityRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Visible task identifiers.</returns>
    [HttpPost("visibility")]
    [ProducesResponseType(typeof(TaskVisibilityResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskVisibilityResponse>> VisibilityBatch(
        [FromBody] TaskVisibilityRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var ids = (request.TaskIds ?? []).Distinct().ToList();
        if (ids.Count > TaskVisibilityRules.MaxBatchSize)
        {
            throw new Tasks.Api.Application.Exceptions.ValidationAppException(
                "taskIds",
                $"At most {TaskVisibilityRules.MaxBatchSize} task identifiers are allowed.");
        }

        var visible = await _access.FilterVisibleTaskIdsAsync(ids, cancellationToken).ConfigureAwait(false);
        return Ok(new TaskVisibilityResponse(visible));
    }

    /// <summary>
    /// Returns the full task card.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The task card.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TaskDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskDetailResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var task = await _tasks.GetAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(task);
    }

    /// <summary>
    /// Creates a task. Requires the Idempotency-Key header.
    /// </summary>
    /// <param name="request"><see cref="CreateTaskRequest"/>.</param>
    /// <param name="idempotencyKey">Idempotency key unique per user for 24 hours.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created or replayed task card.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(TaskDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(TaskDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskDetailResponse>> Create(
        [FromBody] CreateTaskRequest request,
        [FromHeader(Name = IdempotencyRules.HeaderName)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var created = await _tasks.CreateAsync(new CreateTaskCommand(request, idempotencyKey), cancellationToken)
            .ConfigureAwait(false);
        if (created.Replayed)
        {
            return Ok(created.Task);
        }

        return Created($"/api/v1/tasks/{created.Task.Id}", created.Task);
    }

    /// <summary>
    /// Updates title, description, type, and people. Status is not changed here.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="request"><see cref="UpdateTaskRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated task card.</returns>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(TaskDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskDetailResponse>> Update(
        Guid id,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _tasks.UpdateAsync(new UpdateTaskCommand(id, request), cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// Changes status when the type workflow allows the transition.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="request"><see cref="ChangeTaskStatusRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated task card.</returns>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(TaskDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskDetailResponse>> ChangeStatus(
        Guid id,
        [FromBody] ChangeTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _tasks.ChangeStatusAsync(new ChangeTaskStatusCommand(id, request), cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// Soft-deletes a task.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _tasks.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Restores a soft-deleted task.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The restored task card.</returns>
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(typeof(TaskDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskDetailResponse>> Restore(Guid id, CancellationToken cancellationToken)
    {
        var restored = await _tasks.RestoreAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(restored);
    }

    /// <summary>
    /// Assigns an unassigned task to the caller without changing status.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated task card.</returns>
    [HttpPost("{id:guid}/assignee/me")]
    [ProducesResponseType(typeof(TaskDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskDetailResponse>> AssignMe(Guid id, CancellationToken cancellationToken)
    {
        var assigned = await _tasks.AssignMeAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(assigned);
    }
}
