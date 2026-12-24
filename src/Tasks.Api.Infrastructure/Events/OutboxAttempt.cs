using Microsoft.Extensions.Logging;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Failed outbox delivery details.
/// </summary>
/// <param name="Message">Outbox row.</param>
/// <param name="Error">Failure description.</param>
/// <param name="Now">Current UTC time.</param>
/// <param name="Logger">Logger.</param>
/// <param name="Channel">Channel name for logs.</param>
public sealed record OutboxFailure(
    OutboxMessage Message,
    string Error,
    DateTimeOffset Now,
    ILogger Logger,
    string Channel);

/// <summary>
/// Applies retry or terminal failure to an outbox row.
/// </summary>
public static class OutboxAttempt
{
    /// <summary>
    /// Records a failed attempt and schedules retry or marks the row failed.
    /// </summary>
    /// <param name="failure">Failure details.</param>
    public static void RegisterFailure(OutboxFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        ArgumentNullException.ThrowIfNull(failure.Message);
        ArgumentNullException.ThrowIfNull(failure.Logger);
        var message = failure.Message;
        message.AttemptCount++;
        message.LastError = Truncate(failure.Error);
        if (OutboxRetryPolicy.IsExhausted(message.AttemptCount))
        {
            message.Status = OutboxStatus.Failed;
            failure.Logger.LogError(
                "{Channel} event {EventId} failed after {AttemptCount} attempts: {Error}",
                failure.Channel,
                message.EventId,
                message.AttemptCount,
                message.LastError);
            return;
        }

        message.NextAttemptAt = failure.Now.Add(OutboxRetryPolicy.DelayAfter(message.AttemptCount));
        failure.Logger.LogWarning(
            "{Channel} event {EventId} attempt {AttemptCount} failed; next retry at {NextAttemptAt}: {Error}",
            failure.Channel,
            message.EventId,
            message.AttemptCount,
            message.NextAttemptAt,
            message.LastError);
    }

    private static string Truncate(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return "Delivery failed.";
        }

        return error.Length <= 2000 ? error : error[..2000];
    }
}
