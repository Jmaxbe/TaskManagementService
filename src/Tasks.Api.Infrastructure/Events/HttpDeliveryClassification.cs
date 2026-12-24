namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Classifies HTTP listener responses for retry and circuit-breaker handling.
/// </summary>
public enum HttpDeliveryKind
{
    /// <summary>The listener accepted the event.</summary>
    Success,

    /// <summary>A 5xx, 408, timeout, or transport failure that should trip the circuit.</summary>
    TransientFailure,

    /// <summary>A 4xx contract error that is logged separately and does not trip the circuit.</summary>
    ContractError,

    /// <summary>The circuit is open, so the call was not attempted.</summary>
    CircuitOpen,
}

/// <summary>
/// HTTP listener delivery classification helpers.
/// </summary>
public static class HttpDeliveryClassifier
{
    /// <summary>
    /// HTTP 408 Request Timeout.
    /// </summary>
    public const int RequestTimeoutStatusCode = 408;

    /// <summary>
    /// Classifies an HTTP status code from the listener.
    /// </summary>
    /// <param name="statusCode">HTTP status code.</param>
    /// <returns>Delivery classification.</returns>
    public static HttpDeliveryKind ClassifyStatus(int statusCode)
    {
        if (statusCode is >= 200 and <= 299)
        {
            return HttpDeliveryKind.Success;
        }

        if (IsCircuitFailureStatus(statusCode) || statusCode >= 500 || statusCode < 400)
        {
            return HttpDeliveryKind.TransientFailure;
        }

        return HttpDeliveryKind.ContractError;
    }

    /// <summary>
    /// Determines whether a status code counts as a circuit-breaker failure.
    /// </summary>
    /// <param name="statusCode">HTTP status code.</param>
    /// <returns><see langword="true"/> for 5xx and 408 responses.</returns>
    public static bool IsCircuitFailureStatus(int statusCode)
    {
        return statusCode >= 500 || statusCode == RequestTimeoutStatusCode;
    }
}
