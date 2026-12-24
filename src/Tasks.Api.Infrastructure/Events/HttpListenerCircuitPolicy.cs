using Polly;
using Polly.Extensions.Http;

namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Builds the HTTP listener circuit-breaker policy.
/// </summary>
public static class HttpListenerCircuitPolicy
{
    /// <summary>
    /// Creates a circuit breaker that opens after consecutive transient failures.
    /// </summary>
    /// <param name="failures">Consecutive failures that open the circuit.</param>
    /// <param name="breakDuration"><see cref="TimeSpan"/>.</param>
    /// <returns>HTTP policy.</returns>
    public static IAsyncPolicy<HttpResponseMessage> Create(int failures, TimeSpan breakDuration)
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .Or<TaskCanceledException>()
            .OrResult(response => HttpDeliveryClassifier.IsCircuitFailureStatus((int)response.StatusCode))
            .CircuitBreakerAsync(Math.Max(1, failures), breakDuration);
    }
}
