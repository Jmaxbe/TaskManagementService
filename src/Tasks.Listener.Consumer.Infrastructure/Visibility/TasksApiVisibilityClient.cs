using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Contracts;
using Microsoft.AspNetCore.Http;
using Tasks.Listener.Consumer.Application.Abstractions;
using Tasks.Listener.Consumer.Application.Exceptions;

namespace Tasks.Listener.Consumer.Infrastructure.Visibility;

/// <summary>
/// Calls Tasks.Api visibility endpoints with the caller's user JWT.
/// </summary>
public sealed class TasksApiVisibilityClient : ITaskVisibilityClient
{
    /// <summary>
    /// Named HTTP client for Tasks.Api.
    /// </summary>
    public const string HttpClientName = "TasksApi";

    /// <summary>
    /// Maximum task identifiers per Tasks.Api visibility batch.
    /// </summary>
    public const int VisibilityBatchSize = TaskVisibilityLimits.MaxBatchSize;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="TasksApiVisibilityClient"/> class.
    /// </summary>
    /// <param name="httpClientFactory"><see cref="IHttpClientFactory"/>.</param>
    /// <param name="httpContextAccessor"><see cref="IHttpContextAccessor"/>.</param>
    public TasksApiVisibilityClient(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor)
    {
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public async Task<bool> CanAccessAsync(Guid taskId, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(
                new HttpRequestMessage(HttpMethod.Get, $"/api/v1/tasks/{taskId}/visibility"),
                cancellationToken)
            .ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        await EnsureUpstreamSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        return response.IsSuccessStatusCode;
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<Guid>> FilterVisibleAsync(
        IReadOnlyList<Guid> taskIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(taskIds);
        var visible = new HashSet<Guid>();
        var chunks = taskIds.Count == 0
            ? new[] { Array.Empty<Guid>() }
            : taskIds.Distinct().Chunk(VisibilityBatchSize);
        foreach (var chunk in chunks)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tasks/visibility")
            {
                Content = JsonContent.Create(new { taskIds = chunk }),
            };
            using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            await EnsureUpstreamSuccessAsync(response, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadFromJsonAsync<VisibilityResponse>(cancellationToken)
                .ConfigureAwait(false);
            if (body?.VisibleTaskIds is null)
            {
                continue;
            }

            foreach (var id in body.VisibleTaskIds)
            {
                visible.Add(id);
            }
        }

        return visible;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        AttachUserToken(request);
        var client = _httpClientFactory.CreateClient(HttpClientName);
        try
        {
            return await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new UpstreamListenerException(503, "Tasks.Api visibility request timed out.");
        }
        catch (HttpRequestException)
        {
            throw new UpstreamListenerException(503, "Tasks.Api is unavailable.");
        }
    }

    private static async Task EnsureUpstreamSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        if (status >= 500 || status == 408)
        {
            throw new UpstreamListenerException(502, "Tasks.Api visibility request failed.");
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedListenerException();
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            var code = await ReadErrorCodeAsync(response, cancellationToken).ConfigureAwait(false);
            var message = string.Equals(code, "password_change_required", StringComparison.Ordinal)
                ? "Password change is required before using this API."
                : "You do not have permission to perform this action.";
            throw new ForbiddenListenerException(code ?? "forbidden", message);
        }

        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NotFound)
        {
            throw new UpstreamListenerException(502, "Tasks.Api visibility request failed.");
        }
    }

    private static async Task<string?> ReadErrorCodeAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            if (document.RootElement.TryGetProperty("code", out var code))
            {
                return code.GetString();
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private void AttachUserToken(HttpRequestMessage request)
    {
        var header = _httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(header)
            && AuthenticationHeaderValue.TryParse(header, out var parsed))
        {
            request.Headers.Authorization = parsed;
        }
    }

    private sealed record VisibilityResponse(IReadOnlyList<Guid> VisibleTaskIds);
}
