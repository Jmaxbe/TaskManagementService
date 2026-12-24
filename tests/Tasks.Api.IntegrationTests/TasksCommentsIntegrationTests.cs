using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for tasks, comments, permissions, and idempotency.
/// </summary>
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public sealed class TasksCommentsIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly TasksApiWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="TasksCommentsIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">API host with PostgreSQL.</param>
    public TasksCommentsIntegrationTests(TasksApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Covers create, list, get, patch, status, assign-me, comments, delete, restore, and idempotency.
    /// </summary>
    [Fact]
    public async Task Tasks_CreateListGetPatchStatusAssignDeleteRestoreCommentsIdempotency()
    {
        var env = await CreateProjectEnvironmentAsync();
        var createBody = new
        {
            projectId = env.ProjectId,
            typeId = env.TypeId,
            title = "Ship slice",
            description = "Implement tasks",
            assigneeId = (Guid?)null,
            coAuthorIds = new[] { env.Member.Id },
            watcherIds = new[] { env.Viewer.Id },
        };

        using var missingKey = await env.OwnerClient.PostAsJsonAsync("/api/v1/tasks", createBody);
        Assert.Equal(HttpStatusCode.BadRequest, missingKey.StatusCode);

        using var createdResponse = await PostTaskAsync(env.OwnerClient, createBody, "create-1");
        var createdJson = await createdResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = JsonSerializer.Deserialize<TaskDetailDto>(createdJson, JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Ship slice", created.Title);
        Assert.Equal(env.InitialStatusId, created.Status.Id);
        Assert.Equal(env.Owner.Id, created.Reporter.Id);
        Assert.Null(created.Assignee);
        Assert.Contains(created.AllowedNextStatuses, status => status.Id == env.InProgressStatusId);
        Assert.True(created.AllowedActions.CanEdit);
        Assert.False(string.IsNullOrWhiteSpace(created.Reporter.AvatarUrl));

        using var replayResponse = await PostTaskAsync(env.OwnerClient, createBody, "create-1");
        Assert.Equal(HttpStatusCode.OK, replayResponse.StatusCode);
        var replayed = await replayResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(replayed);
        Assert.Equal(created.Id, replayed.Id);

        using var conflictResponse = await PostTaskAsync(
            env.OwnerClient,
            new
            {
                projectId = env.ProjectId,
                typeId = env.TypeId,
                title = "Different",
                description = "Implement tasks",
                assigneeId = (Guid?)null,
                coAuthorIds = new[] { env.Member.Id },
                watcherIds = new[] { env.Viewer.Id },
            },
            "create-1");
        Assert.Equal(HttpStatusCode.Conflict, conflictResponse.StatusCode);

        using var outsiderCreate = await PostTaskAsync(
            env.OwnerClient,
            new
            {
                projectId = env.ProjectId,
                typeId = env.TypeId,
                title = "Bad assignee",
                assigneeId = env.Outsider.Id,
            },
            "create-outsider");
        Assert.Equal(HttpStatusCode.BadRequest, outsiderCreate.StatusCode);

        using var listResponse = await env.MemberClient.GetAsync($"/api/v1/tasks?projectId={env.ProjectId}&search=Ship");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<TaskListDto>(JsonOptions);
        Assert.NotNull(list);
        var item = Assert.Single(list.Items!);
        Assert.Equal(created.Id, item.Id);
        Assert.Equal(env.Owner.Id, item.DisplayUser.Id);
        Assert.False(string.IsNullOrWhiteSpace(item.DisplayUser.AvatarUrl));

        using var groupedResponse = await env.OwnerClient.GetAsync($"/api/v1/tasks?projectId={env.ProjectId}&groupBy=status");
        Assert.Equal(HttpStatusCode.OK, groupedResponse.StatusCode);
        var grouped = await groupedResponse.Content.ReadFromJsonAsync<TaskListDto>(JsonOptions);
        Assert.NotNull(grouped);
        Assert.NotNull(grouped.Groups);
        Assert.Contains(grouped.Groups, group => group.Key == env.InitialStatusId.ToString() && group.TotalCount == 1);

        using var getResponse = await env.MemberClient.GetAsync($"/api/v1/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var clearAssigneeFalse = await env.ViewerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}",
            new { clearAssignee = false });
        Assert.Equal(HttpStatusCode.BadRequest, clearAssigneeFalse.StatusCode);

        using var viewerTitle = await env.ViewerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}",
            new { clearAssignee = false, title = "Hijack" });
        Assert.Equal(HttpStatusCode.Forbidden, viewerTitle.StatusCode);

        using var patchResponse = await env.OwnerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}",
            new { title = "Ship slice now", description = "Updated" });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var patched = await patchResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(patched);
        Assert.Equal("Ship slice now", patched.Title);
        Assert.Equal(env.InitialStatusId, patched.Status.Id);

        using var forbiddenTransition = await env.OwnerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/status",
            new { statusId = env.DoneStatusId });
        Assert.Equal(HttpStatusCode.Conflict, forbiddenTransition.StatusCode);

        using var statusResponse = await env.OwnerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/status",
            new { statusId = env.InProgressStatusId });
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        var inProgress = await statusResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(inProgress);
        Assert.Equal(env.InProgressStatusId, inProgress.Status.Id);

        using var assignResponse = await env.MemberClient.PostAsync($"/api/v1/tasks/{created.Id}/assignee/me", content: null);
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        var assigned = await assignResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(assigned);
        Assert.Equal(env.Member.Id, assigned.Assignee!.Id);
        Assert.Equal(env.InProgressStatusId, assigned.Status.Id);

        using var listAssigned = await env.OwnerClient.GetAsync($"/api/v1/tasks?projectId={env.ProjectId}");
        var assignedList = await listAssigned.Content.ReadFromJsonAsync<TaskListDto>(JsonOptions);
        Assert.NotNull(assignedList);
        Assert.Equal(env.Member.Id, Assert.Single(assignedList.Items!).DisplayUser.Id);

        using var commentResponse = await env.ViewerClient.PostAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/comments",
            new { body = "Watching this" });
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        var comment = await commentResponse.Content.ReadFromJsonAsync<CommentDto>(JsonOptions);
        Assert.NotNull(comment);

        using var commentsList = await env.ViewerClient.GetAsync($"/api/v1/tasks/{created.Id}/comments");
        Assert.Equal(HttpStatusCode.OK, commentsList.StatusCode);
        var comments = await commentsList.Content.ReadFromJsonAsync<CommentListDto>(JsonOptions);
        Assert.NotNull(comments);
        Assert.Contains(comments.Items, item => item.Id == comment.Id && item.Body == "Watching this");

        using var editComment = await env.ViewerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/comments/{comment.Id}",
            new { body = "Still watching" });
        Assert.Equal(HttpStatusCode.OK, editComment.StatusCode);

        using var memberEditComment = await env.MemberClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/comments/{comment.Id}",
            new { body = "Nope" });
        Assert.Equal(HttpStatusCode.Forbidden, memberEditComment.StatusCode);

        using var cardWithComments = await env.OwnerClient.GetAsync($"/api/v1/tasks/{created.Id}");
        var card = await cardWithComments.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(card);
        Assert.Contains(card.Comments.Items, item => item.Id == comment.Id && item.Body == "Still watching");

        using var deleteComment = await env.OwnerClient.DeleteAsync($"/api/v1/tasks/{created.Id}/comments/{comment.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteComment.StatusCode);

        using var deleteTask = await env.OwnerClient.DeleteAsync($"/api/v1/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteTask.StatusCode);

        using var getDeleted = await env.OwnerClient.GetAsync($"/api/v1/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeleted.StatusCode);

        using var restoreTask = await env.OwnerClient.PostAsync($"/api/v1/tasks/{created.Id}/restore", content: null);
        Assert.Equal(HttpStatusCode.OK, restoreTask.StatusCode);

        using var deleteType = await env.OwnerClient.DeleteAsync($"/api/v1/projects/{env.ProjectId}/types/{env.TypeId}");
        Assert.Equal(HttpStatusCode.Conflict, deleteType.StatusCode);
    }

    /// <summary>
    /// A viewer sees a task only when on it; a member sees every project task.
    /// Soft-deleted projects hide tasks and restore brings back tasks that were not deleted separately.
    /// </summary>
    [Fact]
    public async Task Tasks_ViewerVisibilityAndProjectSoftDelete()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var visibleCreate = await PostTaskAsync(
            env.OwnerClient,
            new
            {
                projectId = env.ProjectId,
                typeId = env.TypeId,
                title = "Viewer can see",
                watcherIds = new[] { env.Viewer.Id },
            },
            "visible-1");
        Assert.Equal(HttpStatusCode.Created, visibleCreate.StatusCode);
        var visible = await visibleCreate.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(visible);

        using var hiddenCreate = await PostTaskAsync(
            env.OwnerClient,
            new { projectId = env.ProjectId, typeId = env.TypeId, title = "Viewer cannot see" },
            "hidden-1");
        Assert.Equal(HttpStatusCode.Created, hiddenCreate.StatusCode);
        var hidden = await hiddenCreate.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(hidden);

        using var separatelyDeletedCreate = await PostTaskAsync(
            env.OwnerClient,
            new { projectId = env.ProjectId, typeId = env.TypeId, title = "Deleted separately" },
            "deleted-1");
        var separatelyDeleted = await separatelyDeletedCreate.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(separatelyDeleted);
        using var deleteSeparate = await env.OwnerClient.DeleteAsync($"/api/v1/tasks/{separatelyDeleted.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteSeparate.StatusCode);

        using var viewerVisible = await env.ViewerClient.GetAsync($"/api/v1/tasks/{visible.Id}");
        Assert.Equal(HttpStatusCode.OK, viewerVisible.StatusCode);

        using var viewerHidden = await env.ViewerClient.GetAsync($"/api/v1/tasks/{hidden.Id}");
        Assert.Equal(HttpStatusCode.NotFound, viewerHidden.StatusCode);

        using var viewerList = await env.ViewerClient.GetAsync($"/api/v1/tasks?projectId={env.ProjectId}");
        var viewerItems = await viewerList.Content.ReadFromJsonAsync<TaskListDto>(JsonOptions);
        Assert.NotNull(viewerItems);
        Assert.Contains(viewerItems.Items!, item => item.Id == visible.Id);
        Assert.DoesNotContain(viewerItems.Items!, item => item.Id == hidden.Id);

        using var memberList = await env.MemberClient.GetAsync($"/api/v1/tasks?projectId={env.ProjectId}");
        var memberItems = await memberList.Content.ReadFromJsonAsync<TaskListDto>(JsonOptions);
        Assert.NotNull(memberItems);
        Assert.Contains(memberItems.Items!, item => item.Id == hidden.Id);

        using var outsiderGet = await env.OutsiderClient.GetAsync($"/api/v1/tasks/{visible.Id}");
        Assert.Equal(HttpStatusCode.NotFound, outsiderGet.StatusCode);

        using var deleteProject = await env.OwnerClient.DeleteAsync($"/api/v1/projects/{env.ProjectId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteProject.StatusCode);

        using var hiddenByProject = await env.OwnerClient.GetAsync($"/api/v1/tasks/{visible.Id}");
        Assert.Equal(HttpStatusCode.NotFound, hiddenByProject.StatusCode);

        using var restoreProject = await env.OwnerClient.PostAsync($"/api/v1/projects/{env.ProjectId}/restore", content: null);
        Assert.Equal(HttpStatusCode.OK, restoreProject.StatusCode);

        using var restoredVisible = await env.OwnerClient.GetAsync($"/api/v1/tasks/{visible.Id}");
        Assert.Equal(HttpStatusCode.OK, restoredVisible.StatusCode);

        using var stillDeleted = await env.OwnerClient.GetAsync($"/api/v1/tasks/{separatelyDeleted.Id}");
        Assert.Equal(HttpStatusCode.NotFound, stillDeleted.StatusCode);
    }

    /// <summary>
    /// Invalid titles are rejected and watchers cannot edit task fields.
    /// </summary>
    [Fact]
    public async Task Tasks_ValidationAndWatcherReadOnly()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var invalid = await PostTaskAsync(
            env.OwnerClient,
            new { projectId = env.ProjectId, typeId = env.TypeId, title = "" },
            "invalid-title");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var createdResponse = await PostTaskAsync(
            env.OwnerClient,
            new
            {
                projectId = env.ProjectId,
                typeId = env.TypeId,
                title = "Watched",
                watcherIds = new[] { env.Viewer.Id },
            },
            "watched-1");
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(created);

        using var watcherPatch = await env.ViewerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}",
            new { title = "Hacked" });
        Assert.Equal(HttpStatusCode.Forbidden, watcherPatch.StatusCode);
    }

    /// <summary>
    /// A Viewer watcher cannot take an unassigned task. A Member can still take it.
    /// </summary>
    [Fact]
    public async Task AssignMe_ViewerWatcher_ReturnsForbidden_MemberCanTake()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var createdResponse = await PostTaskAsync(
            env.OwnerClient,
            new
            {
                projectId = env.ProjectId,
                typeId = env.TypeId,
                title = "Unassigned watched",
                watcherIds = new[] { env.Viewer.Id },
            },
            "viewer-take");
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Null(created.Assignee);

        using var viewerTake = await env.ViewerClient.PostAsync($"/api/v1/tasks/{created.Id}/assignee/me", content: null);
        Assert.Equal(HttpStatusCode.Forbidden, viewerTake.StatusCode);

        using var stillUnassigned = await env.OwnerClient.GetAsync($"/api/v1/tasks/{created.Id}");
        var card = await stillUnassigned.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(card);
        Assert.Null(card.Assignee);

        using var viewerEdit = await env.ViewerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}",
            new { title = "Viewer still read-only" });
        Assert.Equal(HttpStatusCode.Forbidden, viewerEdit.StatusCode);

        using var memberTake = await env.MemberClient.PostAsync($"/api/v1/tasks/{created.Id}/assignee/me", content: null);
        Assert.Equal(HttpStatusCode.OK, memberTake.StatusCode);
        var assigned = await memberTake.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(assigned);
        Assert.Equal(env.Member.Id, assigned.Assignee!.Id);
    }

    /// <summary>
    /// Removing a project member clears assignee, coauthor, and watcher on live and soft-deleted tasks.
    /// </summary>
    [Fact]
    public async Task RemoveMember_ClearsTaskPeopleIncludingSoftDeletedTasks()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var liveResponse = await PostTaskAsync(
            env.OwnerClient,
            new
            {
                projectId = env.ProjectId,
                typeId = env.TypeId,
                title = "Live assignment",
                assigneeId = env.Member.Id,
                coAuthorIds = new[] { env.Member.Id },
                watcherIds = new[] { env.Member.Id },
            },
            "member-live");
        var live = await liveResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(live);

        using var deletedResponse = await PostTaskAsync(
            env.OwnerClient,
            new
            {
                projectId = env.ProjectId,
                typeId = env.TypeId,
                title = "Deleted assignment",
                assigneeId = env.Member.Id,
                coAuthorIds = new[] { env.Member.Id },
                watcherIds = new[] { env.Member.Id },
            },
            "member-deleted");
        var deleted = await deletedResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(deleted);
        using var deleteTask = await env.OwnerClient.DeleteAsync($"/api/v1/tasks/{deleted.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteTask.StatusCode);

        using var removeMember = await env.OwnerClient.DeleteAsync($"/api/v1/projects/{env.ProjectId}/members/{env.Member.Id}");
        Assert.Equal(HttpStatusCode.NoContent, removeMember.StatusCode);

        using var liveGet = await env.OwnerClient.GetAsync($"/api/v1/tasks/{live.Id}");
        var liveCard = await liveGet.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(liveCard);
        Assert.Null(liveCard.Assignee);
        Assert.DoesNotContain(liveCard.CoAuthors, person => person.Id == env.Member.Id);
        Assert.DoesNotContain(liveCard.Watchers, person => person.Id == env.Member.Id);

        using var restoreDeleted = await env.OwnerClient.PostAsync($"/api/v1/tasks/{deleted.Id}/restore", content: null);
        Assert.Equal(HttpStatusCode.OK, restoreDeleted.StatusCode);
        var restored = await restoreDeleted.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(restored);
        Assert.Null(restored.Assignee);
        Assert.DoesNotContain(restored.CoAuthors, person => person.Id == env.Member.Id);
        Assert.DoesNotContain(restored.Watchers, person => person.Id == env.Member.Id);
    }

    /// <summary>
    /// Idempotent replay returns the original task after membership changes and after soft delete.
    /// </summary>
    [Fact]
    public async Task Create_IdempotentReplay_IgnoresLaterMembershipAndSoftDelete()
    {
        var env = await CreateProjectEnvironmentAsync();
        var body = new { projectId = env.ProjectId, typeId = env.TypeId, title = "Replay me" };
        using var createdResponse = await PostTaskAsync(env.MemberClient, body, "replay-member");
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(created);

        using var removeMember = await env.OwnerClient.DeleteAsync($"/api/v1/projects/{env.ProjectId}/members/{env.Member.Id}");
        Assert.Equal(HttpStatusCode.NoContent, removeMember.StatusCode);

        using var replayAfterRemoval = await PostTaskAsync(env.MemberClient, body, "replay-member");
        Assert.Equal(HttpStatusCode.OK, replayAfterRemoval.StatusCode);
        var replayed = await replayAfterRemoval.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(replayed);
        Assert.Equal(created.Id, replayed.Id);

        using var deleteTask = await env.OwnerClient.DeleteAsync($"/api/v1/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteTask.StatusCode);

        using var replayAfterDelete = await PostTaskAsync(env.MemberClient, body, "replay-member");
        Assert.Equal(HttpStatusCode.OK, replayAfterDelete.StatusCode);
        var replayedDeleted = await replayAfterDelete.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(replayedDeleted);
        Assert.Equal(created.Id, replayedDeleted.Id);
    }

    /// <summary>
    /// Type and status delete return 409 when a soft-deleted task still references them.
    /// </summary>
    [Fact]
    public async Task DeleteTypeOrStatus_WhenSoftDeletedTaskExists_ReturnsConflict()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var createType = await env.OwnerClient.PostAsJsonAsync(
            $"/api/v1/projects/{env.ProjectId}/types",
            new { name = "Bug" });
        Assert.Equal(HttpStatusCode.Created, createType.StatusCode);
        var bugType = await createType.Content.ReadFromJsonAsync<TaskWorkflowTypeDto>(JsonOptions);
        Assert.NotNull(bugType);
        var inProgress = bugType.Statuses.Single(status => status.Name == "InProgress");

        using var createdResponse = await PostTaskAsync(
            env.OwnerClient,
            new { projectId = env.ProjectId, typeId = bugType.Id, title = "Soft deleted bug" },
            "soft-type");
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(created);
        using var toInProgress = await env.OwnerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/status",
            new { statusId = inProgress.StatusId });
        Assert.Equal(HttpStatusCode.OK, toInProgress.StatusCode);
        using var deleteTask = await env.OwnerClient.DeleteAsync($"/api/v1/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteTask.StatusCode);

        using var deleteStatus = await env.OwnerClient.DeleteAsync(
            $"/api/v1/projects/{env.ProjectId}/types/{bugType.Id}/statuses/{inProgress.StatusId}");
        Assert.Equal(HttpStatusCode.Conflict, deleteStatus.StatusCode);

        using var deleteType = await env.OwnerClient.DeleteAsync($"/api/v1/projects/{env.ProjectId}/types/{bugType.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteType.StatusCode);
    }

    /// <summary>
    /// Deactivating a type blocks creating or moving tasks onto it.
    /// </summary>
    [Fact]
    public async Task DeactivateType_BlocksCreateAndMove()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var createType = await env.OwnerClient.PostAsJsonAsync(
            $"/api/v1/projects/{env.ProjectId}/types",
            new { name = "Bug" });
        Assert.Equal(HttpStatusCode.Created, createType.StatusCode);
        var bugType = await createType.Content.ReadFromJsonAsync<TaskWorkflowTypeDto>(JsonOptions);
        Assert.NotNull(bugType);

        using var createdResponse = await PostTaskAsync(
            env.OwnerClient,
            new { projectId = env.ProjectId, typeId = env.TypeId, title = "Move later" },
            "deactivate-move");
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(created);

        using var deactivate = await env.OwnerClient.PutAsJsonAsync(
            $"/api/v1/projects/{env.ProjectId}/types/{bugType.Id}",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        var deactivated = await deactivate.Content.ReadFromJsonAsync<TaskWorkflowTypeDto>(JsonOptions);
        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        using var createOnInactive = await PostTaskAsync(
            env.OwnerClient,
            new { projectId = env.ProjectId, typeId = bugType.Id, title = "Inactive type" },
            "deactivate-create");
        Assert.Equal(HttpStatusCode.Conflict, createOnInactive.StatusCode);

        using var moveToInactive = await env.OwnerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}",
            new { typeId = bugType.Id });
        Assert.Equal(HttpStatusCode.Conflict, moveToInactive.StatusCode);
    }

    /// <summary>
    /// The comment author can delete their own comment, and the deleted comment is hidden afterwards.
    /// </summary>
    [Fact]
    public async Task AuthorDeleteComment_HidesSoftDeletedComment()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var createdResponse = await PostTaskAsync(
            env.OwnerClient,
            new { projectId = env.ProjectId, typeId = env.TypeId, title = "Commented" },
            "author-comment");
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(created);

        using var commentResponse = await env.MemberClient.PostAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/comments",
            new { body = "Author comment" });
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        var comment = await commentResponse.Content.ReadFromJsonAsync<CommentDto>(JsonOptions);
        Assert.NotNull(comment);

        using var deleteComment = await env.MemberClient.DeleteAsync(
            $"/api/v1/tasks/{created.Id}/comments/{comment.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteComment.StatusCode);

        using var commentsList = await env.OwnerClient.GetAsync($"/api/v1/tasks/{created.Id}/comments");
        var comments = await commentsList.Content.ReadFromJsonAsync<CommentListDto>(JsonOptions);
        Assert.NotNull(comments);
        Assert.DoesNotContain(comments.Items, item => item.Id == comment.Id);

        using var cardResponse = await env.OwnerClient.GetAsync($"/api/v1/tasks/{created.Id}");
        var card = await cardResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(card);
        Assert.DoesNotContain(card.Comments.Items, item => item.Id == comment.Id);
    }

    /// <summary>
    /// A reporter removed from the project can still GET the live task.
    /// </summary>
    [Fact]
    public async Task Get_ReporterRemovedFromProject_StillSeesTask()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var createdResponse = await PostTaskAsync(
            env.MemberClient,
            new { projectId = env.ProjectId, typeId = env.TypeId, title = "Reporter stays visible" },
            "reporter-removed");
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(created);

        using var removeMember = await env.OwnerClient.DeleteAsync($"/api/v1/projects/{env.ProjectId}/members/{env.Member.Id}");
        Assert.Equal(HttpStatusCode.NoContent, removeMember.StatusCode);

        using var getResponse = await env.MemberClient.GetAsync($"/api/v1/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var card = await getResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(card);
        Assert.Equal(created.Id, card.Id);
        Assert.Equal(env.Member.Id, card.Reporter.Id);
    }

    /// <summary>
    /// Covers page size limits, search length, sort/filter/groupBy, assignee delete denial, and full card fields.
    /// </summary>
    [Fact]
    public async Task Tasks_ListValidationFiltersAndCardFields()
    {
        var env = await CreateProjectEnvironmentAsync();
        using var firstResponse = await PostTaskAsync(
            env.OwnerClient,
            new
            {
                projectId = env.ProjectId,
                typeId = env.TypeId,
                title = "Alpha card",
                description = "Full card",
                assigneeId = env.Member.Id,
                coAuthorIds = new[] { env.Member.Id },
                watcherIds = new[] { env.Viewer.Id },
            },
            "card-1");
        var first = await firstResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(first);
        using var secondResponse = await PostTaskAsync(
            env.OwnerClient,
            new { projectId = env.ProjectId, typeId = env.TypeId, title = "Beta card" },
            "card-2");
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);

        using var pageSize = await env.OwnerClient.GetAsync("/api/v1/tasks?pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, pageSize.StatusCode);

        using var longSearch = await env.OwnerClient.GetAsync($"/api/v1/tasks?search={new string('a', 201)}");
        Assert.Equal(HttpStatusCode.BadRequest, longSearch.StatusCode);

        using var filtered = await env.OwnerClient.GetAsync(
            $"/api/v1/tasks?projectId={env.ProjectId}&typeId={env.TypeId}&assigneeId={env.Member.Id}&reporterId={env.Owner.Id}&status=New&sort=title&sortDir=asc");
        Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);
        var filteredList = await filtered.Content.ReadFromJsonAsync<TaskListDto>(JsonOptions);
        Assert.NotNull(filteredList);
        Assert.Equal(first.Id, Assert.Single(filteredList.Items!).Id);

        using var sorted = await env.OwnerClient.GetAsync($"/api/v1/tasks?projectId={env.ProjectId}&sort=title&sortDir=asc");
        var sortedList = await sorted.Content.ReadFromJsonAsync<TaskListDto>(JsonOptions);
        Assert.NotNull(sortedList);
        Assert.Equal("Alpha card", sortedList.Items![0].Title);
        Assert.Equal("Beta card", sortedList.Items[1].Title);

        using var grouped = await env.OwnerClient.GetAsync($"/api/v1/tasks?projectId={env.ProjectId}&groupBy=assignee");
        var groupedList = await grouped.Content.ReadFromJsonAsync<TaskListDto>(JsonOptions);
        Assert.NotNull(groupedList);
        Assert.Contains(groupedList.Groups!, group => group.Key == env.Member.Id.ToString());
        Assert.Contains(groupedList.Groups!, group => group.Key == "unassigned");

        using var cardResponse = await env.OwnerClient.GetAsync($"/api/v1/tasks/{first.Id}");
        var card = await cardResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(card);
        Assert.Equal("Alpha card", card.Title);
        Assert.Equal("Full card", card.Description);
        Assert.Equal(env.ProjectId, card.Project.Id);
        Assert.Equal(env.TypeId, card.Type.Id);
        Assert.Equal(env.InitialStatusId, card.Status.Id);
        Assert.Equal(env.Owner.Id, card.Reporter.Id);
        Assert.Equal(env.Member.Id, card.Assignee!.Id);
        Assert.Contains(card.CoAuthors, person => person.Id == env.Member.Id);
        Assert.Contains(card.Watchers, person => person.Id == env.Viewer.Id);
        Assert.False(string.IsNullOrWhiteSpace(card.Reporter.AvatarUrl));
        Assert.True(card.AllowedActions.CanEdit);
        Assert.Contains(card.AllowedNextStatuses, status => status.Id == env.InProgressStatusId);
        Assert.NotNull(card.Comments);

        using var assigneeDelete = await env.MemberClient.DeleteAsync($"/api/v1/tasks/{first.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, assigneeDelete.StatusCode);

        using var ownerDelete = await env.OwnerClient.DeleteAsync($"/api/v1/tasks/{first.Id}");
        Assert.Equal(HttpStatusCode.NoContent, ownerDelete.StatusCode);
        using var assigneeRestore = await env.MemberClient.PostAsync($"/api/v1/tasks/{first.Id}/restore", content: null);
        Assert.Equal(HttpStatusCode.Forbidden, assigneeRestore.StatusCode);
    }

    private async Task<TaskEnvironment> CreateProjectEnvironmentAsync()
    {
        var adminClient = _factory.CreateClient();
        var ownerClient = _factory.CreateClient();
        var memberClient = _factory.CreateClient();
        var viewerClient = _factory.CreateClient();
        var outsiderClient = _factory.CreateClient();
        var owner = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));
        var member = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, memberClient, "Changed12"));
        var viewer = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, viewerClient, "Changed12"));
        var outsider = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, outsiderClient, "Changed12"));

        using var projectResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/projects",
            new { name = $"Tasks-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Created, projectResponse.StatusCode);
        var project = await projectResponse.Content.ReadFromJsonAsync<TaskProjectDto>(JsonOptions);
        Assert.NotNull(project);

        using var addMember = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{project.Id}/members",
            new { userId = member.Id, role = "Member" });
        Assert.Equal(HttpStatusCode.Created, addMember.StatusCode);
        using var addViewer = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{project.Id}/members",
            new { userId = viewer.Id, role = "Viewer" });
        Assert.Equal(HttpStatusCode.Created, addViewer.StatusCode);

        using var typesResponse = await ownerClient.GetAsync($"/api/v1/projects/{project.Id}/types");
        var types = await typesResponse.Content.ReadFromJsonAsync<List<TaskWorkflowTypeDto>>(JsonOptions);
        Assert.NotNull(types);
        var type = Assert.Single(types);
        var initial = type.Statuses.Single(status => status.IsInitial);
        var inProgress = type.Statuses.Single(status => status.Name == "InProgress");
        var done = type.Statuses.Single(status => status.Name == "Done");
        return new TaskEnvironment(
            ownerClient,
            memberClient,
            viewerClient,
            outsiderClient,
            owner,
            member,
            viewer,
            outsider,
            project.Id,
            type.Id,
            initial.StatusId,
            inProgress.StatusId,
            done.StatusId);
    }

    private static async Task<HttpResponseMessage> PostTaskAsync(HttpClient client, object body, string idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tasks")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        return await client.SendAsync(request);
    }
}

internal sealed record TaskEnvironment(
    HttpClient OwnerClient,
    HttpClient MemberClient,
    HttpClient ViewerClient,
    HttpClient OutsiderClient,
    ReadyUser Owner,
    ReadyUser Member,
    ReadyUser Viewer,
    ReadyUser Outsider,
    Guid ProjectId,
    Guid TypeId,
    Guid InitialStatusId,
    Guid InProgressStatusId,
    Guid DoneStatusId);

internal sealed record TaskProjectDto(Guid Id, string Name);

internal sealed record TaskWorkflowTypeDto(Guid Id, string Name, bool IsActive, List<TaskStatusDto> Statuses);

internal sealed record TaskStatusDto(Guid StatusId, string Name, bool IsInitial, bool IsFinal);

internal sealed record TaskPersonDto(Guid Id, string Email, string DisplayName, string AvatarUrl);

internal sealed record TaskStatusCardDto(Guid Id, string Name, bool IsFinal);

internal sealed record TaskListItemDto(Guid Id, string Title, TaskStatusCardDto Status, TaskPersonDto DisplayUser);

internal sealed record TaskGroupDto(string Key, int TotalCount, List<TaskListItemDto> Items);

internal sealed record TaskListDto(
    List<TaskListItemDto>? Items,
    int Page,
    int PageSize,
    int? TotalCount,
    List<TaskGroupDto>? Groups);

internal sealed record CommentDto(Guid Id, Guid TaskId, string Body);

internal sealed record CommentListDto(List<CommentDto> Items, int Page, int PageSize, int TotalCount);

internal sealed record TaskAllowedActionsDto(bool CanEdit, bool CanAssign, bool CanChangeStatus);

internal sealed record TaskProjectCardDto(Guid Id, string Name);

internal sealed record TaskTypeCardDto(Guid Id, string Name);

internal sealed record TaskDetailDto(
    Guid Id,
    string Title,
    string? Description,
    TaskProjectCardDto Project,
    TaskTypeCardDto Type,
    TaskStatusCardDto Status,
    TaskPersonDto Reporter,
    TaskPersonDto? Assignee,
    List<TaskPersonDto> CoAuthors,
    List<TaskPersonDto> Watchers,
    TaskAllowedActionsDto AllowedActions,
    List<TaskStatusCardDto> AllowedNextStatuses,
    CommentListDto Comments);
