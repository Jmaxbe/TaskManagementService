using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;
using Tasks.Api.Domain.Tasks;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for task permissions, workflow transitions, idempotency rules, and display user selection.
/// </summary>
public sealed class TaskPermissionTransitionTests
{
    /// <summary>
    /// A project member sees every task; a viewer sees a task only when on it.
    /// </summary>
    [Fact]
    public void CanView_MemberSeesAll_ViewerSeesOnlyAssignedTasks()
    {
        var reporter = User();
        var member = User();
        var viewer = User();
        var outsider = User();
        var task = Task(reporter.Id);
        var memberAccess = Access(member, ProjectRole.Member, task);
        var viewerOffTask = Access(viewer, ProjectRole.Viewer, task);
        task.Watchers.Add(new TaskWatcher { UserId = viewer.Id });
        var viewerOnTask = Access(viewer, ProjectRole.Viewer, task);
        var outsiderAccess = new TaskAccessCheck(outsider, Membership: null, task, [], []);

        Assert.True(TaskPermissions.CanView(memberAccess));
        Assert.False(TaskPermissions.CanView(viewerOffTask));
        Assert.True(TaskPermissions.CanView(viewerOnTask));
        Assert.False(TaskPermissions.CanView(outsiderAccess));
        Assert.True(TaskPermissions.CanView(new TaskAccessCheck(reporter, Membership: null, task, [], [])));
        Assert.True(TaskPermissions.CanView(Access(AdminUser(), membership: null, task)));
    }

    /// <summary>
    /// Watchers cannot edit; reporter, assignee, coauthor, owner, and admin can.
    /// </summary>
    [Fact]
    public void CanEdit_ExcludesWatchersAndPlainMembers()
    {
        var reporter = User();
        var assignee = User();
        var coauthor = User();
        var watcher = User();
        var member = User();
        var task = Task(reporter.Id);
        task.AssigneeId = assignee.Id;
        task.CoAuthors.Add(new TaskCoAuthor { UserId = coauthor.Id });
        task.Watchers.Add(new TaskWatcher { UserId = watcher.Id });

        Assert.True(TaskPermissions.CanEdit(Access(reporter, ProjectRole.Member, task)));
        Assert.True(TaskPermissions.CanEdit(Access(assignee, ProjectRole.Member, task)));
        Assert.True(TaskPermissions.CanEdit(Access(coauthor, ProjectRole.Member, task)));
        Assert.False(TaskPermissions.CanEdit(Access(watcher, ProjectRole.Member, task)));
        Assert.False(TaskPermissions.CanEdit(Access(member, ProjectRole.Member, task)));
        Assert.True(TaskPermissions.CanEdit(Access(User(), ProjectRole.Owner, task)));
        Assert.True(TaskPermissions.CanAssign(Access(reporter, ProjectRole.Member, task)));
        Assert.False(TaskPermissions.CanAssign(Access(assignee, ProjectRole.Member, task)));
        Assert.True(TaskPermissions.CanDeleteOrRestore(Access(reporter, ProjectRole.Member, task)));
        Assert.False(TaskPermissions.CanDeleteOrRestore(Access(assignee, ProjectRole.Member, task)));
        Assert.True(TaskPermissions.CanTake(Access(member, ProjectRole.Member, Task(reporter.Id))));
    }

    /// <summary>
    /// A Viewer cannot take an unassigned task, including when they are a watcher.
    /// A Member who can see the unassigned task may still take it.
    /// </summary>
    [Fact]
    public void CanTake_AllowsMemberAndRejectsViewerWatcher()
    {
        var reporter = User();
        var member = User();
        var viewer = User();
        var unassigned = Task(reporter.Id);
        unassigned.Watchers.Add(new TaskWatcher { UserId = viewer.Id });
        unassigned.Watchers.Add(new TaskWatcher { UserId = member.Id });

        Assert.True(TaskPermissions.CanTake(Access(member, ProjectRole.Member, unassigned)));
        Assert.False(TaskPermissions.CanTake(Access(viewer, ProjectRole.Viewer, unassigned)));
        Assert.True(TaskPermissions.CanView(Access(viewer, ProjectRole.Viewer, unassigned)));
        Assert.False(TaskPermissions.CanEdit(Access(viewer, ProjectRole.Viewer, unassigned)));
    }

    /// <summary>
    /// Default workflow allows New to InProgress and rejects New to Done.
    /// </summary>
    [Fact]
    public void IsTransitionAllowed_FollowsTypeWorkflow()
    {
        var workflow = DefaultWorkflow.CopyTo(Guid.NewGuid());
        var newStatus = workflow.Statuses.Single(status => status.Name == DefaultWorkflow.NewStatusName);
        var inProgress = workflow.Statuses.Single(status => status.Name == DefaultWorkflow.InProgressStatusName);
        var done = workflow.Statuses.Single(status => status.Name == DefaultWorkflow.DoneStatusName);

        Assert.True(TaskWorkflow.IsTransitionAllowed(
            new TaskTransitionCheck(workflow.Transitions, newStatus.StatusId, inProgress.StatusId)));
        Assert.False(TaskWorkflow.IsTransitionAllowed(
            new TaskTransitionCheck(workflow.Transitions, newStatus.StatusId, done.StatusId)));
        Assert.True(TaskWorkflow.IsTransitionAllowed(
            new TaskTransitionCheck(workflow.Transitions, done.StatusId, inProgress.StatusId)));

        var next = TaskWorkflow.AllowedNextStatuses(
            new TaskNextStatusQuery(workflow.Statuses, workflow.Transitions, newStatus.StatusId));
        Assert.Equal(inProgress.StatusId, Assert.Single(next).StatusId);
    }

    /// <summary>
    /// Idempotency keys expire after 24 hours and replay only when the body hash matches.
    /// </summary>
    [Fact]
    public void IdempotencyRules_EnforceRetentionAndBodyMatch()
    {
        var created = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        var expires = IdempotencyRules.ExpiresAt(created);

        Assert.Equal("abc", IdempotencyRules.RequireKey("  abc  "));
        Assert.Throws<ArgumentException>(() => IdempotencyRules.RequireKey(" "));
        Assert.True(IdempotencyRules.IsActive(expires, created.AddHours(23)));
        Assert.False(IdempotencyRules.IsActive(expires, created.AddHours(24)));
        Assert.True(IdempotencyRules.MatchesBody("AAA", "AAA"));
        Assert.False(IdempotencyRules.MatchesBody("AAA", "BBB"));
    }

    /// <summary>
    /// Compact list items show the assignee when set, otherwise the reporter.
    /// </summary>
    [Fact]
    public void DisplayUser_PrefersAssigneeThenReporter()
    {
        var reporterId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();

        Assert.Equal(reporterId, TaskDisplayUser.SelectUserId(new TaskDisplayPeople(AssigneeId: null, reporterId)));
        Assert.Equal(assigneeId, TaskDisplayUser.SelectUserId(new TaskDisplayPeople(assigneeId, reporterId)));
    }

    /// <summary>
    /// Title, description, and comment length limits match the requirements.
    /// </summary>
    [Fact]
    public void FieldRules_EnforceTitleDescriptionAndCommentLimits()
    {
        Assert.Equal("Hello", TaskFieldRules.RequireTitle("  Hello  "));
        Assert.Throws<ArgumentException>(() => TaskFieldRules.RequireTitle(" "));
        Assert.Throws<ArgumentException>(() => TaskFieldRules.RequireTitle(new string('a', 201)));
        Assert.Throws<ArgumentException>(() => TaskFieldRules.OptionalDescription(new string('a', 4001)));
        Assert.Equal("Note", TaskFieldRules.RequireCommentBody(" Note "));
        Assert.Throws<ArgumentException>(() => TaskFieldRules.RequireCommentBody(""));
        Assert.Throws<ArgumentException>(() => TaskFieldRules.RequireCommentBody(new string('a', 4001)));
    }

    private static User User()
    {
        return new User { Id = Guid.NewGuid(), IsActive = true };
    }

    private static User AdminUser()
    {
        return new User { Id = Guid.NewGuid(), IsActive = true, IsSystemAdmin = true };
    }

    private static TaskItem Task(Guid reporterId)
    {
        return new TaskItem { Id = Guid.NewGuid(), ReporterId = reporterId };
    }

    private static TaskAccessCheck Access(User actor, ProjectRole? role, TaskItem task)
    {
        ProjectMember? membership = role is null
            ? null
            : new ProjectMember { UserId = actor.Id, Role = role.Value };
        return new TaskAccessCheck(
            actor,
            membership,
            task,
            task.CoAuthors.Select(item => item.UserId).ToList(),
            task.Watchers.Select(item => item.UserId).ToList());
    }

    private static TaskAccessCheck Access(User actor, ProjectMember? membership, TaskItem task)
    {
        return new TaskAccessCheck(
            actor,
            membership,
            task,
            task.CoAuthors.Select(item => item.UserId).ToList(),
            task.Watchers.Select(item => item.UserId).ToList());
    }
}
