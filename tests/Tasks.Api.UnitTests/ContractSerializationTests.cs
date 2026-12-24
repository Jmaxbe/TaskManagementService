using System.Text.Json;
using BuildingBlocks.Contracts;
using BuildingBlocks.Contracts.Payloads;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for shared event contract serialization.
/// </summary>
public sealed class ContractSerializationTests
{
    private static readonly Guid EventId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid ActorUserId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid ProjectId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid TaskId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid TypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid StatusId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid NextStatusId = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly Guid AssigneeId = Guid.Parse("88888888-8888-8888-8888-888888888888");
    private static readonly Guid CoAuthorId = Guid.Parse("99999999-9999-9999-9999-999999999999");
    private static readonly Guid WatcherId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid CommentId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly DateTimeOffset OccurredAt = DateTimeOffset.Parse("2026-01-01T00:00:00Z");

    /// <summary>
    /// Round-trips a task-created event and asserts envelope fields.
    /// </summary>
    [Fact]
    public void TaskCreatedEvent_RoundTripsEnvelopeAndPayload()
    {
        var payload = new TaskCreatedPayload(
            Title: "Write foundation",
            Description: "Skeleton slice",
            TypeId: TypeId,
            StatusId: StatusId,
            ReporterId: ActorUserId,
            AssigneeId: AssigneeId,
            CoAuthorIds: [CoAuthorId],
            WatcherIds: [WatcherId]);

        var original = CreateEvent(EventType.TaskCreated, payload);
        var json = JsonSerializer.Serialize(original, JsonSerializerOptionsHelper.Default);
        var deserialized = Deserialize<TaskCreatedPayload>(json);

        Assert.Contains("\"contractVersion\":1", json, StringComparison.Ordinal);
        Assert.Contains("\"eventType\":\"taskCreated\"", json, StringComparison.Ordinal);
        AssertEnvelope(original, deserialized);
        Assert.Equal(payload.Title, deserialized.Payload.Title);
        Assert.Equal(payload.Description, deserialized.Payload.Description);
        Assert.Equal(payload.TypeId, deserialized.Payload.TypeId);
        Assert.Equal(payload.StatusId, deserialized.Payload.StatusId);
        Assert.Equal(payload.ReporterId, deserialized.Payload.ReporterId);
        Assert.Equal(payload.AssigneeId, deserialized.Payload.AssigneeId);
        Assert.Equal(payload.CoAuthorIds, deserialized.Payload.CoAuthorIds);
        Assert.Equal(payload.WatcherIds, deserialized.Payload.WatcherIds);
    }

    /// <summary>
    /// Round-trips a task-updated event.
    /// </summary>
    [Fact]
    public void TaskUpdatedEvent_RoundTrips()
    {
        var payload = new TaskUpdatedPayload(
            Title: "Updated title",
            Description: "Updated description",
            TypeId: TypeId,
            PreviousAssigneeId: null,
            AssigneeId: AssigneeId,
            CoAuthorIds: [CoAuthorId],
            WatcherIds: [WatcherId]);

        var deserialized = RoundTrip(EventType.TaskUpdated, payload);

        Assert.Equal(payload.Title, deserialized.Payload.Title);
        Assert.Equal(payload.Description, deserialized.Payload.Description);
        Assert.Equal(payload.TypeId, deserialized.Payload.TypeId);
        Assert.Equal(payload.PreviousAssigneeId, deserialized.Payload.PreviousAssigneeId);
        Assert.Equal(payload.AssigneeId, deserialized.Payload.AssigneeId);
        Assert.Equal(payload.CoAuthorIds, deserialized.Payload.CoAuthorIds);
        Assert.Equal(payload.WatcherIds, deserialized.Payload.WatcherIds);
    }

    /// <summary>
    /// Round-trips a task-status-changed event.
    /// </summary>
    [Fact]
    public void TaskStatusChangedEvent_RoundTrips()
    {
        var payload = new TaskStatusChangedPayload(StatusId, NextStatusId);
        var deserialized = RoundTrip(EventType.TaskStatusChanged, payload);

        Assert.Equal(payload.FromStatusId, deserialized.Payload.FromStatusId);
        Assert.Equal(payload.ToStatusId, deserialized.Payload.ToStatusId);
    }

    /// <summary>
    /// Round-trips a task-assigned event.
    /// </summary>
    [Fact]
    public void TaskAssignedEvent_RoundTrips()
    {
        var payload = new TaskAssignedPayload(null, AssigneeId);
        var deserialized = RoundTrip(EventType.TaskAssigned, payload);

        Assert.Equal(payload.PreviousAssigneeId, deserialized.Payload.PreviousAssigneeId);
        Assert.Equal(payload.AssigneeId, deserialized.Payload.AssigneeId);
    }

    /// <summary>
    /// Round-trips a task-deleted event.
    /// </summary>
    [Fact]
    public void TaskDeletedEvent_RoundTrips()
    {
        var payload = new TaskDeletedPayload(OccurredAt);
        var deserialized = RoundTrip(EventType.TaskDeleted, payload);

        Assert.Equal(payload.DeletedAt, deserialized.Payload.DeletedAt);
    }

    /// <summary>
    /// Round-trips a task-restored event.
    /// </summary>
    [Fact]
    public void TaskRestoredEvent_RoundTrips()
    {
        var payload = new TaskRestoredPayload(OccurredAt);
        var deserialized = RoundTrip(EventType.TaskRestored, payload);

        Assert.Equal(payload.RestoredAt, deserialized.Payload.RestoredAt);
    }

    /// <summary>
    /// Round-trips a comment-added event.
    /// </summary>
    [Fact]
    public void CommentAddedEvent_RoundTrips()
    {
        var payload = new CommentAddedPayload(CommentId, ActorUserId, "Looks good");
        var deserialized = RoundTrip(EventType.CommentAdded, payload);

        Assert.Equal(payload.CommentId, deserialized.Payload.CommentId);
        Assert.Equal(payload.AuthorId, deserialized.Payload.AuthorId);
        Assert.Equal(payload.Body, deserialized.Payload.Body);
    }

    /// <summary>
    /// Round-trips a comment-updated event.
    /// </summary>
    [Fact]
    public void CommentUpdatedEvent_RoundTrips()
    {
        var payload = new CommentUpdatedPayload(CommentId, "Updated comment");
        var deserialized = RoundTrip(EventType.CommentUpdated, payload);

        Assert.Equal(payload.CommentId, deserialized.Payload.CommentId);
        Assert.Equal(payload.Body, deserialized.Payload.Body);
    }

    /// <summary>
    /// Round-trips a comment-deleted event.
    /// </summary>
    [Fact]
    public void CommentDeletedEvent_RoundTrips()
    {
        var payload = new CommentDeletedPayload(CommentId, OccurredAt);
        var deserialized = RoundTrip(EventType.CommentDeleted, payload);

        Assert.Equal(payload.CommentId, deserialized.Payload.CommentId);
        Assert.Equal(payload.DeletedAt, deserialized.Payload.DeletedAt);
    }

    private static TaskEvent<TPayload> CreateEvent<TPayload>(EventType eventType, TPayload payload)
        where TPayload : class
    {
        return new TaskEvent<TPayload>(
            EventId: EventId,
            OccurredAt: OccurredAt,
            ActorUserId: ActorUserId,
            ProjectId: ProjectId,
            TaskId: TaskId,
            EventType: eventType,
            Payload: payload);
    }

    private static TaskEvent<TPayload> Deserialize<TPayload>(string json)
        where TPayload : class
    {
        var deserialized = JsonSerializer.Deserialize<TaskEvent<TPayload>>(
            json,
            JsonSerializerOptionsHelper.Default);
        Assert.NotNull(deserialized);
        return deserialized;
    }

    private static void AssertEnvelope<TPayload>(TaskEvent<TPayload> expected, TaskEvent<TPayload> actual)
        where TPayload : class
    {
        Assert.Equal(expected.EventId, actual.EventId);
        Assert.Equal(expected.OccurredAt, actual.OccurredAt);
        Assert.Equal(expected.ActorUserId, actual.ActorUserId);
        Assert.Equal(expected.ProjectId, actual.ProjectId);
        Assert.Equal(expected.TaskId, actual.TaskId);
        Assert.Equal(expected.EventType, actual.EventType);
        Assert.Equal(expected.ContractVersion, actual.ContractVersion);
        Assert.Equal(TaskEvent.CurrentContractVersion, actual.ContractVersion);
    }

    private static TaskEvent<TPayload> RoundTrip<TPayload>(EventType eventType, TPayload payload)
        where TPayload : class
    {
        var original = CreateEvent(eventType, payload);
        var json = JsonSerializer.Serialize(original, JsonSerializerOptionsHelper.Default);
        var deserialized = Deserialize<TPayload>(json);
        var eventTypeName = JsonNamingPolicy.CamelCase.ConvertName(eventType.ToString());

        Assert.Contains($"\"eventType\":\"{eventTypeName}\"", json, StringComparison.Ordinal);
        AssertEnvelope(original, deserialized);
        return deserialized;
    }
}
