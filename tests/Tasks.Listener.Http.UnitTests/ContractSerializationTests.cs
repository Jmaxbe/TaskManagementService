using System.Text.Json;
using BuildingBlocks.Contracts;
using BuildingBlocks.Contracts.Payloads;

namespace Tasks.Listener.Http.UnitTests;

/// <summary>
/// Contract serialize/deserialize tests for the HTTP listener.
/// </summary>
public sealed class ContractSerializationTests
{
    /// <summary>
    /// Serializes and deserializes a task-created event consumed by the HTTP listener.
    /// </summary>
    [Fact]
    public void TaskCreatedEvent_SerializesAndDeserializes()
    {
        var payload = new TaskCreatedPayload(
            Title: "Listener task",
            Description: null,
            TypeId: Guid.Parse("11111111-1111-1111-1111-111111111111"),
            StatusId: Guid.Parse("22222222-2222-2222-2222-222222222222"),
            ReporterId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
            AssigneeId: Guid.Parse("88888888-8888-8888-8888-888888888888"),
            CoAuthorIds: [Guid.Parse("99999999-9999-9999-9999-999999999999")],
            WatcherIds: [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]);

        var original = new TaskEvent<TaskCreatedPayload>(
            EventId: Guid.Parse("44444444-4444-4444-4444-444444444444"),
            OccurredAt: DateTimeOffset.Parse("2026-01-01T00:00:00Z"),
            ActorUserId: payload.ReporterId,
            ProjectId: Guid.Parse("55555555-5555-5555-5555-555555555555"),
            TaskId: Guid.Parse("66666666-6666-6666-6666-666666666666"),
            EventType: EventType.TaskCreated,
            Payload: payload);

        var json = JsonSerializer.Serialize(original, JsonSerializerOptionsHelper.Default);
        var deserialized = JsonSerializer.Deserialize<TaskEvent<TaskCreatedPayload>>(
            json,
            JsonSerializerOptionsHelper.Default);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.OccurredAt, deserialized.OccurredAt);
        Assert.Equal(original.ActorUserId, deserialized.ActorUserId);
        Assert.Equal(original.ProjectId, deserialized.ProjectId);
        Assert.Equal(original.TaskId, deserialized.TaskId);
        Assert.Equal(original.EventType, deserialized.EventType);
        Assert.Equal(original.ContractVersion, deserialized.ContractVersion);
        Assert.Equal(payload.Title, deserialized.Payload.Title);
        Assert.Equal(payload.CoAuthorIds, deserialized.Payload.CoAuthorIds);
        Assert.Equal(payload.WatcherIds, deserialized.Payload.WatcherIds);
        Assert.Equal(payload.AssigneeId, deserialized.Payload.AssigneeId);
    }

    /// <summary>
    /// Serializes and deserializes a comment-added event consumed by the HTTP listener.
    /// </summary>
    [Fact]
    public void CommentAddedEvent_SerializesAndDeserializes()
    {
        var payload = new CommentAddedPayload(
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            "Synced comment");

        var original = new TaskEvent<CommentAddedPayload>(
            EventId: Guid.Parse("44444444-4444-4444-4444-444444444444"),
            OccurredAt: DateTimeOffset.Parse("2026-01-01T00:00:00Z"),
            ActorUserId: payload.AuthorId,
            ProjectId: Guid.Parse("55555555-5555-5555-5555-555555555555"),
            TaskId: Guid.Parse("66666666-6666-6666-6666-666666666666"),
            EventType: EventType.CommentAdded,
            Payload: payload);

        var json = JsonSerializer.Serialize(original, JsonSerializerOptionsHelper.Default);
        var deserialized = JsonSerializer.Deserialize<TaskEvent<CommentAddedPayload>>(
            json,
            JsonSerializerOptionsHelper.Default);

        Assert.NotNull(deserialized);
        Assert.Equal(EventType.CommentAdded, deserialized.EventType);
        Assert.Equal(payload.CommentId, deserialized.Payload.CommentId);
        Assert.Equal(payload.AuthorId, deserialized.Payload.AuthorId);
        Assert.Equal(payload.Body, deserialized.Payload.Body);
        Assert.Equal(TaskEvent.CurrentContractVersion, deserialized.ContractVersion);
    }
}
