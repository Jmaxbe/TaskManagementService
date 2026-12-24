using Microsoft.AspNetCore.Mvc.Testing;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Hosts Tasks.Api in-memory for integration tests.
/// </summary>
public sealed class TasksApiWebApplicationFactory : WebApplicationFactory<Program>
{
}
