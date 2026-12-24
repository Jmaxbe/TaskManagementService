namespace BuildingBlocks.Contracts;

/// <summary>
/// Event type identifiers published by the task management API.
/// </summary>
public enum EventType
{
    /// <summary>A task was created.</summary>
    TaskCreated = 1,

    /// <summary>Task fields were updated.</summary>
    TaskUpdated = 2,

    /// <summary>A task status changed.</summary>
    TaskStatusChanged = 3,

    /// <summary>A task was assigned.</summary>
    TaskAssigned = 4,

    /// <summary>A task was soft-deleted.</summary>
    TaskDeleted = 5,

    /// <summary>A soft-deleted task was restored.</summary>
    TaskRestored = 6,

    /// <summary>A comment was added to a task.</summary>
    CommentAdded = 7,

    /// <summary>A comment was updated.</summary>
    CommentUpdated = 8,

    /// <summary>A comment was soft-deleted.</summary>
    CommentDeleted = 9
}
