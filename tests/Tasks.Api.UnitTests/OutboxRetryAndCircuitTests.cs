using System.Net;
using Tasks.Api.Infrastructure.Events;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for outbox retry policy and HTTP delivery classification.
/// </summary>
public sealed class OutboxRetryAndCircuitTests
{
    /// <summary>
    /// Verifies exponential backoff grows with the attempt count.
    /// </summary>
    [Fact]
    public void DelayAfter_GrowsExponentially()
    {
        Assert.Equal(TimeSpan.FromSeconds(2), OutboxRetryPolicy.DelayAfter(1));
        Assert.Equal(TimeSpan.FromSeconds(4), OutboxRetryPolicy.DelayAfter(2));
        Assert.Equal(TimeSpan.FromSeconds(8), OutboxRetryPolicy.DelayAfter(3));
        Assert.True(OutboxRetryPolicy.DelayAfter(6) >= OutboxRetryPolicy.DelayAfter(5));
    }

    /// <summary>
    /// Verifies the tenth attempt is terminal.
    /// </summary>
    [Fact]
    public void IsExhausted_AfterMaxAttempts()
    {
        Assert.False(OutboxRetryPolicy.IsExhausted(9));
        Assert.True(OutboxRetryPolicy.IsExhausted(10));
        Assert.Equal(10, OutboxRetryPolicy.MaxAttempts);
    }

    /// <summary>
    /// Verifies 2xx, 4xx, and 5xx classification.
    /// </summary>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="expected">Expected classification.</param>
    [Theory]
    [InlineData(200, HttpDeliveryKind.Success)]
    [InlineData(202, HttpDeliveryKind.Success)]
    [InlineData(400, HttpDeliveryKind.ContractError)]
    [InlineData(401, HttpDeliveryKind.ContractError)]
    [InlineData(404, HttpDeliveryKind.ContractError)]
    [InlineData(408, HttpDeliveryKind.TransientFailure)]
    [InlineData(500, HttpDeliveryKind.TransientFailure)]
    [InlineData(503, HttpDeliveryKind.TransientFailure)]
    public void ClassifyStatus_MapsHttpCodes(int statusCode, HttpDeliveryKind expected)
    {
        Assert.Equal(expected, HttpDeliveryClassifier.ClassifyStatus(statusCode));
        Assert.Equal(statusCode >= 500 || statusCode == 408, HttpDeliveryClassifier.IsCircuitFailureStatus(statusCode));
    }

    /// <summary>
    /// Verifies the circuit opens after five transient failures and stays closed for 4xx.
    /// </summary>
    [Fact]
    public async Task CircuitBreaker_OpensAfterFiveTransientFailures_NotFor4xx()
    {
        var transient = new StatusHandler(HttpStatusCode.InternalServerError);
        using var transientClient = CreateClient(transient);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var response = await transientClient.GetAsync("http://listener/events");
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        }

        await Assert.ThrowsAsync<Polly.CircuitBreaker.BrokenCircuitException<HttpResponseMessage>>(
            () => transientClient.GetAsync("http://listener/events"));

        var contract = new StatusHandler(HttpStatusCode.BadRequest);
        using var contractClient = CreateClient(contract);
        for (var attempt = 0; attempt < 6; attempt++)
        {
            using var response = await contractClient.GetAsync("http://listener/events");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Equal(6, contract.Calls);
    }

    private static HttpClient CreateClient(HttpMessageHandler inner)
    {
        var policy = HttpListenerCircuitPolicy.Create(5, TimeSpan.FromSeconds(30));
        var handler = new Microsoft.Extensions.Http.PolicyHttpMessageHandler(policy)
        {
            InnerHandler = inner,
        };
        return new HttpClient(handler);
    }

    private sealed class StatusHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;

        public StatusHandler(HttpStatusCode statusCode)
        {
            _statusCode = statusCode;
        }

        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(_statusCode));
        }
    }

    /// <summary>
    /// Verifies a failed attempt schedules retry until the maximum is reached.
    /// </summary>
    [Fact]
    public void RegisterFailure_RetriesThenMarksFailed()
    {
        var logger = new Microsoft.Extensions.Logging.Abstractions.NullLogger<object>();
        var message = new SyncOutboxMessage
        {
            EventId = Guid.NewGuid(),
            Status = OutboxStatus.Pending,
            AttemptCount = 0,
        };
        var now = DateTimeOffset.Parse("2026-01-01T00:00:00Z");

        OutboxAttempt.RegisterFailure(new OutboxFailure(message, "timeout", now, logger, "SyncOutbox"));
        Assert.Equal(1, message.AttemptCount);
        Assert.Equal(OutboxStatus.Pending, message.Status);
        Assert.Equal(now.AddSeconds(2), message.NextAttemptAt);

        message.AttemptCount = 9;
        OutboxAttempt.RegisterFailure(new OutboxFailure(message, "timeout", now, logger, "SyncOutbox"));
        Assert.Equal(10, message.AttemptCount);
        Assert.Equal(OutboxStatus.Failed, message.Status);
    }

    /// <summary>
    /// Verifies an open circuit postpones delivery without consuming a retry.
    /// </summary>
    [Fact]
    public void Defer_DoesNotConsumeRetryBudget()
    {
        var logger = new Microsoft.Extensions.Logging.Abstractions.NullLogger<object>();
        var message = new SyncOutboxMessage
        {
            EventId = Guid.NewGuid(),
            Status = OutboxStatus.Pending,
            AttemptCount = 4,
        };
        var nextAttemptAt = DateTimeOffset.Parse("2026-01-01T00:00:30Z");

        OutboxAttempt.Defer(new OutboxDeferral(message, "HTTP listener circuit is open.", nextAttemptAt, logger, "SyncOutbox"));

        Assert.Equal(4, message.AttemptCount);
        Assert.Equal(OutboxStatus.Pending, message.Status);
        Assert.Equal(nextAttemptAt, message.NextAttemptAt);
        Assert.Equal("HTTP listener circuit is open.", message.LastError);
    }
}
