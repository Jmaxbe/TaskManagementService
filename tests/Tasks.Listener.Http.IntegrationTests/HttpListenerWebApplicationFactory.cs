using Microsoft.AspNetCore.Mvc.Testing;

namespace Tasks.Listener.Http.IntegrationTests;

/// <summary>
/// Hosts Tasks.Listener.Http in-memory for integration tests.
/// </summary>
public sealed class HttpListenerWebApplicationFactory : WebApplicationFactory<Program>
{
}
