using Microsoft.AspNetCore.Mvc.Testing;

namespace Tasks.Listener.Consumer.IntegrationTests;

/// <summary>
/// Hosts Tasks.Listener.Consumer in-memory for integration tests.
/// </summary>
public sealed class ConsumerListenerWebApplicationFactory : WebApplicationFactory<Program>
{
}
