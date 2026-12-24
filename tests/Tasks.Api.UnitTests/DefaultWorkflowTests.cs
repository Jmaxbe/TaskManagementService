using Tasks.Api.Domain.Projects;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for copying the global default workflow into a task type.
/// </summary>
public sealed class DefaultWorkflowTests
{
    /// <summary>
    /// Copying produces New, InProgress, and Done with the default transitions.
    /// </summary>
    [Fact]
    public void CopyTo_CreatesDefaultStatusesAndTransitions()
    {
        var taskTypeId = Guid.NewGuid();
        var copied = DefaultWorkflow.CopyTo(taskTypeId);

        Assert.Equal(3, copied.Statuses.Count());
        Assert.All(copied.Statuses, status => Assert.Equal(taskTypeId, status.TaskTypeId));

        var initial = Assert.Single(copied.Statuses, status => status.IsInitial);
        Assert.Equal(DefaultWorkflow.NewStatusName, initial.Name);
        Assert.False(initial.IsFinal);

        var inProgress = Assert.Single(copied.Statuses, status => status.Name == DefaultWorkflow.InProgressStatusName);
        Assert.False(inProgress.IsInitial);
        Assert.False(inProgress.IsFinal);

        var done = Assert.Single(copied.Statuses, status => status.IsFinal);
        Assert.Equal(DefaultWorkflow.DoneStatusName, done.Name);
        Assert.False(done.IsInitial);

        Assert.Equal(4, copied.Transitions.Count());
        Assert.Contains(copied.Transitions, item => item.FromStatusId == initial.StatusId && item.ToStatusId == inProgress.StatusId);
        Assert.Contains(copied.Transitions, item => item.FromStatusId == inProgress.StatusId && item.ToStatusId == initial.StatusId);
        Assert.Contains(copied.Transitions, item => item.FromStatusId == inProgress.StatusId && item.ToStatusId == done.StatusId);
        Assert.Contains(copied.Transitions, item => item.FromStatusId == done.StatusId && item.ToStatusId == inProgress.StatusId);
        Assert.DoesNotContain(copied.Transitions, item => item.FromStatusId == done.StatusId && item.ToStatusId == initial.StatusId);
    }

    /// <summary>
    /// Each copy allocates independent status identifiers.
    /// </summary>
    [Fact]
    public void CopyTo_AllocatesIndependentStatusIds()
    {
        var first = DefaultWorkflow.CopyTo(Guid.NewGuid());
        var second = DefaultWorkflow.CopyTo(Guid.NewGuid());

        Assert.Empty(first.Statuses.Select(status => status.StatusId)
            .Intersect(second.Statuses.Select(status => status.StatusId)));
    }
}
