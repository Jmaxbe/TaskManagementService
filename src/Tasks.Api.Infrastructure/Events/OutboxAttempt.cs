using Microsoft.Extensions.Logging;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Failed outbox delivery details.
/// </summary>
/// <param name="Message"><see cref="OutboxMessage"/>.</param>
/// <param name="Error">Failure description.</param>
/// <param name="Now">Current UTC time.</param>
/// <param name="Logger"><see cref="ILogger"/>.</param>
/// <param name="Channel">Channel name for logs.</param>
public sealed record OutboxFailure(
    OutboxMessage Message,
    string Error,
    DateTimeOffset Now,
    ILogger Logger,
    string Channel);

/// <summary>
/// Deferred outbox delivery details.
/// </summary>
/// <param name="Message"><see cref="OutboxMessage"/>.</param>
/// <param name="Error">Reason the row was postponed.</param>
/// <param name="NextAttemptAt">UTC time of the next delivery try.</param>
/// <param name="Logger"><see cref="ILogger"/>.</param>
/// <param name="Channel">Channel name for logs.</param>
public sealed record OutboxDeferral(
    OutboxMessage Message,
    string Error,
    DateTimeOffset NextAttemptAt,
    ILogger Logger,
    string Channel);

/// <summary>
/// Applies retry or terminal failure to an outbox row.
/// </summary>
public static class OutboxAttempt
{
    /// <summary>
    /// Postpones a pending row without counting a delivery attempt.
    /// </summary>
    /// <param name="deferral"><see cref="OutboxDeferral"/>.</param>
    public static void Defer(OutboxDeferral deferral)
    {
        ArgumentNullException.ThrowIfNull(deferral);
        ArgumentNullException.ThrowIfNull(deferral.Message);
        ArgumentNullException.ThrowIfNull(deferral.Logger);
        var message = deferral.Message;
        message.LastError = Truncate(deferral.Error);
        message.NextAttemptAt = deferral.NextAttemptAt;
        deferral.Logger.LogWarning(
            "{Channel} event {EventId} deferred until {NextAttemptAt}: {Error}",
            deferral.Channel,
            message.EventId,
            message.NextAttemptAt,
            message.LastError);
    }

    /// <summary>
    /// Records a failed attempt and schedules retry or marks the row failed.
    /// </summary>
    /// <param name="failure"><see cref="OutboxFailure"/>.</param>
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
