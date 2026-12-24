using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Tasks;

namespace Tasks.Api.Controllers;

/// <summary>
/// Task comment list, create, update, and soft delete endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/tasks/{taskId:guid}/comments")]
public sealed class TaskCommentsController : ControllerBase
{
    private readonly CommentService _comments;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskCommentsController"/> class.
    /// </summary>
    /// <param name="comments"><see cref="CommentService"/>.</param>
    public TaskCommentsController(CommentService comments)
    {
        _comments = comments;
    }

    /// <summary>
    /// Lists live comments of a visible task.
    /// </summary>
    /// <param name="taskId"><see cref="Guid"/>.</param>
    /// <param name="request"><see cref="CommentListRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Paginated comments.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(CommentListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CommentListResponse>> List(
        Guid taskId,
        [FromQuery] CommentListRequest request,
        CancellationToken cancellationToken)
    {
        var comments = await _comments.ListAsync(new CommentListQueryCommand(taskId, request), cancellationToken)
            .ConfigureAwait(false);
        return Ok(comments);
    }

    /// <summary>
    /// Adds a comment. Anyone who can see the task may comment.
    /// </summary>
    /// <param name="taskId"><see cref="Guid"/>.</param>
    /// <param name="request"><see cref="CreateCommentRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created comment.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CommentResponse>> Create(
        Guid taskId,
        [FromBody] CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _comments.CreateAsync(new CreateCommentCommand(taskId, request), cancellationToken)
            .ConfigureAwait(false);
        return Created($"/api/v1/tasks/{taskId}/comments/{created.Id}", created);
    }

    /// <summary>
    /// Updates a comment. Only the author may edit.
    /// </summary>
    /// <param name="route"><see cref="CommentRoute"/>.</param>
    /// <param name="request"><see cref="UpdateCommentRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated comment.</returns>
    [HttpPatch("{commentId:guid}")]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CommentResponse>> Update(
        [FromRoute] CommentRoute route,
        [FromBody] UpdateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _comments.UpdateAsync(new UpdateCommentCommand(route, request), cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// Soft-deletes a comment.
    /// </summary>
    /// <param name="route"><see cref="CommentRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>No content.</returns>
    [HttpDelete("{commentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete([FromRoute] CommentRoute route, CancellationToken cancellationToken)
    {
        await _comments.DeleteAsync(route, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
