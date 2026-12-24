using System.Net;

namespace Tasks.Listener.Http.IntegrationTests;

/// <summary>
/// Integration tests for the HTTP listener health endpoint.
/// </summary>
public sealed class HealthEndpointTests : IClassFixture<HttpListenerWebApplicationFactory>
{
    private readonly HttpListenerWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="HealthEndpointTests"/> class.
    /// </summary>
    /// <param name="factory">In-memory HTTP listener host.</param>
    public HealthEndpointTests(HttpListenerWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Verifies that GET /health returns HTTP 200.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Health_ReturnsSuccess()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
