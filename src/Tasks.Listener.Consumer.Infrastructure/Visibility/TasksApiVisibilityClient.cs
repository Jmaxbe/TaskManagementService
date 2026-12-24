using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="TasksApiVisibilityClient"/> class.
    /// </summary>
    /// <param name="httpClientFactory">HTTP client factory.</param>
    /// <param name="httpContextAccessor">HTTP context accessor.</param>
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

        EnsureUpstreamSuccess(response);
        return response.IsSuccessStatusCode;
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<Guid>> FilterVisibleAsync(
        IReadOnlyList<Guid> taskIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(taskIds);
        if (taskIds.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var visible = new HashSet<Guid>();
        foreach (var chunk in taskIds.Distinct().Chunk(100))
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tasks/visibility")
            {
                Content = JsonContent.Create(new { taskIds = chunk }),
            };
            using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            EnsureUpstreamSuccess(response);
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

    private static void EnsureUpstreamSuccess(HttpResponseMessage response)
    {
        var status = (int)response.StatusCode;
        if (status >= 500 || status == 408)
        {
            throw new UpstreamListenerException(502, "Tasks.Api visibility request failed.");
        }

        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NotFound)
        {
            throw new UpstreamListenerException(502, "Tasks.Api visibility request failed.");
        }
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
