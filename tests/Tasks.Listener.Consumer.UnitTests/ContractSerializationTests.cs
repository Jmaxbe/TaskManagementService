using System.Text.Json;
using BuildingBlocks.Contracts;
using BuildingBlocks.Contracts.Payloads;

namespace Tasks.Listener.Consumer.UnitTests;

/// <summary>
/// Contract serialize/deserialize tests for the consumer listener.
/// </summary>
public sealed class ContractSerializationTests
{
    /// <summary>
    /// Serializes and deserializes a task-updated event consumed by the RabbitMQ listener.
    /// </summary>
    [Fact]
    public void TaskUpdatedEvent_SerializesAndDeserializes()
    {
        var payload = new TaskUpdatedPayload(
            Title: "Updated listener task",
            Description: "Async path",
            TypeId: Guid.Parse("11111111-1111-1111-1111-111111111111"),
            PreviousAssigneeId: null,
            AssigneeId: Guid.Parse("88888888-8888-8888-8888-888888888888"),
            CoAuthorIds: [Guid.Parse("99999999-9999-9999-9999-999999999999")],
            WatcherIds: [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]);

        var original = new TaskEvent<TaskUpdatedPayload>(
            EventId: Guid.Parse("44444444-4444-4444-4444-444444444444"),
            OccurredAt: DateTimeOffset.Parse("2026-01-01T00:00:00Z"),
            ActorUserId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
            ProjectId: Guid.Parse("55555555-5555-5555-5555-555555555555"),
            TaskId: Guid.Parse("66666666-6666-6666-6666-666666666666"),
            EventType: EventType.TaskUpdated,
            Payload: payload);

        var json = JsonSerializer.Serialize(original, JsonSerializerOptionsHelper.Default);
        var deserialized = JsonSerializer.Deserialize<TaskEvent<TaskUpdatedPayload>>(
            json,
            JsonSerializerOptionsHelper.Default);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.OccurredAt, deserialized.OccurredAt);
        Assert.Equal(original.ActorUserId, deserialized.ActorUserId);
        Assert.Equal(original.ProjectId, deserialized.ProjectId);
        Assert.Equal(original.TaskId, deserialized.TaskId);
        Assert.Equal(EventType.TaskUpdated, deserialized.EventType);
        Assert.Equal(TaskEvent.CurrentContractVersion, deserialized.ContractVersion);
        Assert.Equal(payload.Title, deserialized.Payload.Title);
        Assert.Equal(payload.AssigneeId, deserialized.Payload.AssigneeId);
        Assert.Equal(payload.PreviousAssigneeId, deserialized.Payload.PreviousAssigneeId);
        Assert.Equal(payload.CoAuthorIds, deserialized.Payload.CoAuthorIds);
        Assert.Equal(payload.WatcherIds, deserialized.Payload.WatcherIds);
    }

    /// <summary>
    /// Serializes and deserializes a task-status-changed event consumed by the RabbitMQ listener.
    /// </summary>
    [Fact]
    public void TaskStatusChangedEvent_SerializesAndDeserializes()
    {
        var payload = new TaskStatusChangedPayload(
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Guid.Parse("77777777-7777-7777-7777-777777777777"));

        var original = new TaskEvent<TaskStatusChangedPayload>(
            EventId: Guid.Parse("44444444-4444-4444-4444-444444444444"),
            OccurredAt: DateTimeOffset.Parse("2026-01-01T00:00:00Z"),
            ActorUserId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
            ProjectId: Guid.Parse("55555555-5555-5555-5555-555555555555"),
            TaskId: Guid.Parse("66666666-6666-6666-6666-666666666666"),
            EventType: EventType.TaskStatusChanged,
            Payload: payload);

        var json = JsonSerializer.Serialize(original, JsonSerializerOptionsHelper.Default);
        var deserialized = JsonSerializer.Deserialize<TaskEvent<TaskStatusChangedPayload>>(
            json,
            JsonSerializerOptionsHelper.Default);

        Assert.NotNull(deserialized);
        Assert.Equal(EventType.TaskStatusChanged, deserialized.EventType);
        Assert.Equal(payload.FromStatusId, deserialized.Payload.FromStatusId);
        Assert.Equal(payload.ToStatusId, deserialized.Payload.ToStatusId);
        Assert.Equal(original.EventId, deserialized.EventId);
    }
}
