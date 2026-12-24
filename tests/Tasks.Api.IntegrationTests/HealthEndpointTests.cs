using System.Net;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for the Tasks API health endpoint.
/// </summary>
public sealed class HealthEndpointTests : IClassFixture<TasksApiWebApplicationFactory>
{
    private readonly TasksApiWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="HealthEndpointTests"/> class.
    /// </summary>
    /// <param name="factory">In-memory API host.</param>
    public HealthEndpointTests(TasksApiWebApplicationFactory factory)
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
