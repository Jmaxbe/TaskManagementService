namespace Tasks.Api.Infrastructure.Persistence.Outbox;

/// <summary>
/// Delivery status of an outbox row.
/// </summary>
public enum OutboxStatus
{
    /// <summary>Waiting for delivery or retry.</summary>
    Pending = 0,

    /// <summary>Delivered successfully.</summary>
    Processed = 1,

    /// <summary>Exceeded the maximum retry count.</summary>
    Failed = 2,
}
