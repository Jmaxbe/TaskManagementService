using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;
using Tasks.Listener.Consumer.Application.Exceptions;
using Tasks.Listener.Consumer.Infrastructure.Visibility;

namespace Tasks.Listener.Consumer.UnitTests;

/// <summary>
/// Maps Tasks.Api visibility authentication failures to the same client status.
/// </summary>
public sealed class TasksApiVisibilityClientTests
{
    /// <summary>
    /// A deactivated or unauthenticated Tasks.Api caller yields HTTP 401.
    /// </summary>
    [Fact]
    public async Task CanAccess_WhenTasksApiReturnsUnauthorized_ThrowsUnauthorized()
    {
        var client = CreateClient(HttpStatusCode.Unauthorized, """{"code":"unauthorized"}""");
        var exception = await Assert.ThrowsAsync<UnauthorizedListenerException>(
            () => client.CanAccessAsync(Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(401, exception.StatusCode);
        Assert.Equal("unauthorized", exception.Code);
    }

    /// <summary>
    /// MustChangePassword from Tasks.Api yields HTTP 403 with password_change_required.
    /// </summary>
    [Fact]
    public async Task FilterVisible_WhenPasswordChangeRequired_ThrowsForbidden()
    {
        var client = CreateClient(
            HttpStatusCode.Forbidden,
            """{"code":"password_change_required"}""");
        var exception = await Assert.ThrowsAsync<ForbiddenListenerException>(
            () => client.FilterVisibleAsync([Guid.NewGuid()], CancellationToken.None));
        Assert.Equal(403, exception.StatusCode);
        Assert.Equal("password_change_required", exception.Code);
    }

    /// <summary>
    /// An empty task list still calls Tasks.Api so MustChangePassword cannot skip the gate.
    /// </summary>
    [Fact]
    public async Task FilterVisible_WhenNoTaskIds_StillEnforcesPasswordChange()
    {
        var handler = new StubHandler(
            HttpStatusCode.Forbidden,
            """{"code":"password_change_required"}""");
        var client = CreateClient(handler);
        var exception = await Assert.ThrowsAsync<ForbiddenListenerException>(
            () => client.FilterVisibleAsync([], CancellationToken.None));
        Assert.Equal(403, exception.StatusCode);
        Assert.Equal("password_change_required", exception.Code);
        Assert.Equal(1, handler.CallCount);
    }

    private static TasksApiVisibilityClient CreateClient(HttpStatusCode statusCode, string body)
    {
        return CreateClient(new StubHandler(statusCode, body));
    }

    private static TasksApiVisibilityClient CreateClient(StubHandler handler)
    {
        var factory = new StubHttpClientFactory(handler);
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext(),
        };
        accessor.HttpContext.Request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "user-token").ToString();
        return new TasksApiVisibilityClient(factory, accessor);
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public StubHttpClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

        public HttpClient CreateClient(string name)
        {
            _ = name;
            return new HttpClient(_handler, disposeHandler: false)
            {
                BaseAddress = new Uri("http://tasks-api"),
            };
        }
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string _body;

        public StubHandler(HttpStatusCode statusCode, string body)
        {
            _statusCode = statusCode;
            _body = body;
        }

        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            _ = request;
            _ = cancellationToken;
            CallCount++;
            return Task.FromResult(new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_body),
            });
        }
    }
}
