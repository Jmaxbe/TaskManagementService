using System.Net;
using System.Net.Http.Json;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for invite resend, logout, registration absence, and admin authorization.
/// </summary>
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AuthSecurityIntegrationTests
{
    private readonly TasksApiWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthSecurityIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">API host with PostgreSQL.</param>
    public AuthSecurityIntegrationTests(TasksApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Resend-invite invalidates the previous temporary password.
    /// </summary>
    [Fact]
    public async Task ResendInvite_InvalidatesOldTemporaryPassword()
    {
        using var adminClient = _factory.CreateClient();
        var adminTokens = await ApiTestHelpers.LoginAsync(
            adminClient,
            TasksApiWebApplicationFactory.AdminEmail,
            TasksApiWebApplicationFactory.AdminPassword);
        ApiTestHelpers.UseBearer(adminClient, adminTokens.AccessToken);

        var email = $"resend-{Guid.NewGuid():N}@example.com";
        using var createResponse = await adminClient.PostAsJsonAsync(
            "/api/v1/admin/users",
            new { email, lastName = "Resend", firstName = "User", canCreateProjects = false });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<AdminUserDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(created);
        var firstPassword = _factory.Emails.GetTemporaryPassword(email);

        using var resendResponse = await adminClient.PostAsync($"/api/v1/admin/users/{created.Id}/resend-invite", null);
        Assert.Equal(HttpStatusCode.NoContent, resendResponse.StatusCode);
        var secondPassword = _factory.Emails.GetTemporaryPassword(email);
        Assert.NotEqual(firstPassword, secondPassword);

        using var oldLogin = await adminClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email, password = firstPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        using var userClient = _factory.CreateClient();
        var newLogin = await ApiTestHelpers.LoginAsync(userClient, email, secondPassword);
        Assert.False(string.IsNullOrWhiteSpace(newLogin.AccessToken));
    }

    /// <summary>
    /// Resend after the user already changed the password issues a new temporary password and restores the password-change gate.
    /// </summary>
    [Fact]
    public async Task ResendInvite_AfterPasswordChange_RequiresPasswordChangeAgain()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();
        var user = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, userClient, "Changed12"));

        using var resendResponse = await adminClient.PostAsync($"/api/v1/admin/users/{user.Id}/resend-invite", null);
        Assert.Equal(HttpStatusCode.NoContent, resendResponse.StatusCode);
        var temporaryPassword = _factory.Emails.GetTemporaryPassword(user.Email);

        using var oldLogin = await userClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = user.Email, password = "Changed12" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var firstLogin = await ApiTestHelpers.LoginAsync(userClient, user.Email, temporaryPassword);
        ApiTestHelpers.UseBearer(userClient, firstLogin.AccessToken);
        using var blocked = await userClient.GetAsync("/api/v1/projects");
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        var body = await blocked.Content.ReadAsStringAsync();
        Assert.Contains("password_change_required", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// Logout revokes the refresh token.
    /// </summary>
    [Fact]
    public async Task Logout_RevokesRefreshToken()
    {
        using var client = _factory.CreateClient();
        var tokens = await ApiTestHelpers.LoginAsync(
            client,
            TasksApiWebApplicationFactory.AdminEmail,
            TasksApiWebApplicationFactory.AdminPassword);

        using var logoutResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/logout",
            new { refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        using var refreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
    }

    /// <summary>
    /// There is no public registration endpoint.
    /// </summary>
    [Fact]
    public async Task PublicRegister_IsNotAvailable()
    {
        using var client = _factory.CreateClient();
        using var registerAuth = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email = "nobody@example.com", password = "Secret12" });
        using var registerUsers = await client.PostAsJsonAsync(
            "/api/v1/users",
            new { email = "nobody@example.com", password = "Secret12" });

        Assert.False(registerAuth.IsSuccessStatusCode);
        Assert.False(registerUsers.IsSuccessStatusCode);
        Assert.NotEqual(HttpStatusCode.Created, registerAuth.StatusCode);
        Assert.NotEqual(HttpStatusCode.Created, registerUsers.StatusCode);
    }

    /// <summary>
    /// A regular user cannot call admin user APIs.
    /// </summary>
    [Fact]
    public async Task AdminUsers_RegularUserForbidden()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, userClient, "Changed12"));

        using var listResponse = await userClient.GetAsync("/api/v1/admin/users");
        Assert.Equal(HttpStatusCode.Forbidden, listResponse.StatusCode);

        using var createResponse = await userClient.PostAsJsonAsync(
            "/api/v1/admin/users",
            new { email = "blocked@example.com", lastName = "No", firstName = "Admin", canCreateProjects = false });
        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
    }

    /// <summary>
    /// Concurrent reuse of the same refresh token mints at most one new pair.
    /// </summary>
    [Fact]
    public async Task Refresh_ConcurrentReuse_DoesNotMintTwoPairs()
    {
        using var client = _factory.CreateClient();
        var tokens = await ApiTestHelpers.LoginAsync(
            client,
            TasksApiWebApplicationFactory.AdminEmail,
            TasksApiWebApplicationFactory.AdminPassword);

        var first = client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });
        using var secondClient = _factory.CreateClient();
        var second = secondClient.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens.RefreshToken });
        using var firstResponse = await first;
        using var secondResponse = await second;

        var statuses = new[] { firstResponse.StatusCode, secondResponse.StatusCode };
        Assert.Contains(HttpStatusCode.OK, statuses);
        Assert.Contains(HttpStatusCode.Unauthorized, statuses);
    }
}
