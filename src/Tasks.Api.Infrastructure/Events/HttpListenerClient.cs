using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly.CircuitBreaker;
using Tasks.Api.Infrastructure.Identity;

namespace Tasks.Api.Infrastructure.Events;

/// <summary>
/// Sends outbox envelopes to the HTTP listener with a service JWT.
/// </summary>
public sealed class HttpListenerClient
{
    /// <summary>
    /// Named HTTP client used for listener ingest.
    /// </summary>
    public const string HttpClientName = "HttpListener";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ServiceTokenIssuer _tokens;
    private readonly EventDeliveryOptions _options;
    private readonly ILogger<HttpListenerClient> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpListenerClient"/> class.
    /// </summary>
    /// <param name="httpClientFactory"><see cref="IHttpClientFactory"/>.</param>
    /// <param name="tokens"><see cref="ServiceTokenIssuer"/>.</param>
    /// <param name="options"><see cref="EventDeliveryOptions"/>.</param>
    /// <param name="logger"><see cref="ILogger{HttpListenerClient}"/>.</param>
    public HttpListenerClient(
        IHttpClientFactory httpClientFactory,
        ServiceTokenIssuer tokens,
        IOptions<EventDeliveryOptions> options,
        ILogger<HttpListenerClient> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _httpClientFactory = httpClientFactory;
        _tokens = tokens;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Posts an event envelope to the HTTP listener.
    /// </summary>
    /// <param name="payloadJson">Serialized event envelope.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Delivery classification.</returns>
    public async Task<HttpDeliveryKind> SendAsync(string payloadJson, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadJson);
        var client = _httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.HttpListenerIngestPath);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.CreateListenerToken());
        request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");

        try
        {
            using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var kind = HttpDeliveryClassifier.ClassifyStatus((int)response.StatusCode);
            if (kind == HttpDeliveryKind.ContractError)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                _logger.LogWarning(
                    "HTTP listener contract error {StatusCode} for ingest: {Body}",
                    (int)response.StatusCode,
                    body);
            }

            return kind;
        }
        catch (BrokenCircuitException exception)
        {
            _logger.LogWarning(exception, "HTTP listener circuit is open");
            return HttpDeliveryKind.CircuitOpen;
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "HTTP listener ingest timed out");
            return HttpDeliveryKind.TransientFailure;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "HTTP listener ingest failed");
            return HttpDeliveryKind.TransientFailure;
        }
    }
}
