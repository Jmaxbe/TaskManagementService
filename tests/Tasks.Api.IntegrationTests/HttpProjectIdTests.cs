using Microsoft.AspNetCore.Http;
using Tasks.Api.Auth;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Tests for project identifier log enrichment.
/// </summary>
public sealed class HttpProjectIdTests
{
    /// <summary>
    /// Project routes expose the identifier as <c>id</c>.
    /// </summary>
    [Fact]
    public void From_ReadsRouteIdOnProjectRoutes()
    {
        var projectId = Guid.NewGuid().ToString();
        var context = new DefaultHttpContext();
        context.Request.Path = $"/api/v1/projects/{projectId}";
        context.Request.RouteValues["id"] = projectId;

        Assert.Equal(projectId, HttpProjectId.From(context));
    }

    /// <summary>
    /// Nested project routes still use route <c>projectId</c> when that is the project identifier.
    /// </summary>
    [Fact]
    public void From_PrefersProjectIdRouteValueWhenPresent()
    {
        var projectId = Guid.NewGuid().ToString();
        var context = new DefaultHttpContext();
        context.Request.Path = $"/api/v1/projects/{projectId}/members";
        context.Request.RouteValues["projectId"] = projectId;
        context.Request.RouteValues["userId"] = Guid.NewGuid().ToString();

        Assert.Equal(projectId, HttpProjectId.From(context));
    }

    /// <summary>
    /// Task routes keep using query or explicit <c>projectId</c> and do not treat task <c>id</c> as a project.
    /// </summary>
    [Fact]
    public void From_DoesNotTreatTaskRouteIdAsProjectId()
    {
        var taskId = Guid.NewGuid().ToString();
        var context = new DefaultHttpContext();
        context.Request.Path = $"/api/v1/tasks/{taskId}";
        context.Request.RouteValues["id"] = taskId;

        Assert.Null(HttpProjectId.From(context));
    }

    /// <summary>
    /// Query-string <c>projectId</c> is used when the route has no project identifier.
    /// </summary>
    [Fact]
    public void From_ReadsQueryProjectId()
    {
        var projectId = Guid.NewGuid().ToString();
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/tasks";
        context.Request.QueryString = new QueryString($"?projectId={projectId}");

        Assert.Equal(projectId, HttpProjectId.From(context));
    }
}
