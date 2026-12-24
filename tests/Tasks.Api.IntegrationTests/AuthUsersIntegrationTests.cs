using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for authentication, user administration, and search.
/// </summary>
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AuthUsersIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly TasksApiWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthUsersIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">API host with PostgreSQL.</param>
    public AuthUsersIntegrationTests(TasksApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Covers seed admin login, invite, first-login password change, refresh rotation, suggest, and deactivate.
    /// </summary>
    [Fact]
    public async Task AuthUsers_SeedInviteChangePasswordRefreshSuggestDeactivate()
    {
        using var client = _factory.CreateClient();
        var adminTokens = await LoginAsync(client, TasksApiWebApplicationFactory.AdminEmail, TasksApiWebApplicationFactory.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminTokens.AccessToken);

        using var meResponse = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var adminMe = await meResponse.Content.ReadFromJsonAsync<MeDto>(JsonOptions);
        Assert.NotNull(adminMe);
        Assert.True(adminMe.IsSystemAdmin);
        Assert.False(adminMe.MustChangePassword);

        var email = $"user-{Guid.NewGuid():N}@example.com";
        using var createResponse = await client.PostAsJsonAsync(
            "/api/v1/admin/users",
            new
            {
                email,
                lastName = "Ivanov",
                firstName = "Ivan",
                middleName = "Ivanovich",
                canCreateProjects = false,
            });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdJson = await createResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Temporary password", createdJson, StringComparison.OrdinalIgnoreCase);
        var created = JsonSerializer.Deserialize<AdminUserDto>(createdJson, JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(email, created.Email);
        Assert.True(created.MustChangePassword);
        Assert.Equal($"/api/v1/admin/users/{created.Id}", createResponse.Headers.Location?.OriginalString);
        using var getCreated = await client.GetAsync($"/api/v1/admin/users/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getCreated.StatusCode);

        var invite = _factory.Emails.GetLast(email);
        Assert.Equal("Your Task Management Service account", invite.Subject);
        Assert.Contains("Login URL:", invite.Body, StringComparison.Ordinal);
        Assert.Contains($"Email: {email}", invite.Body, StringComparison.Ordinal);
        Assert.Contains("Temporary password:", invite.Body, StringComparison.Ordinal);
        Assert.Contains("You must change this password on first login.", invite.Body, StringComparison.Ordinal);
        var temporaryPassword = _factory.Emails.GetTemporaryPassword(email);
        using var userClient = _factory.CreateClient();
        var firstLogin = await LoginAsync(userClient, email, temporaryPassword);
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", firstLogin.AccessToken);

        using var blocked = await userClient.GetAsync("/api/v1/users/suggest?q=iv");
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        var blockedBody = await blocked.Content.ReadAsStringAsync();
        Assert.Contains("password_change_required", blockedBody, StringComparison.Ordinal);

        using var userMeResponse = await userClient.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, userMeResponse.StatusCode);
        var userMe = await userMeResponse.Content.ReadFromJsonAsync<MeDto>(JsonOptions);
        Assert.NotNull(userMe);
        Assert.True(userMe.MustChangePassword);

        const string newPassword = "Changed12";
        using var changeResponse = await userClient.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new { currentPassword = temporaryPassword, newPassword });
        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);

        using var refreshAfterChange = await userClient.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = firstLogin.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterChange.StatusCode);

        using var afterChangeMe = await userClient.GetAsync("/api/v1/auth/me");
        var changedMe = await afterChangeMe.Content.ReadFromJsonAsync<MeDto>(JsonOptions);
        Assert.NotNull(changedMe);
        Assert.False(changedMe.MustChangePassword);

        var afterChangeLogin = await LoginAsync(userClient, email, newPassword);
        var rotated = await RefreshAsync(userClient, afterChangeLogin.RefreshToken);
        Assert.NotEqual(afterChangeLogin.RefreshToken, rotated.RefreshToken);
        using var reuseOld = await userClient.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = afterChangeLogin.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuseOld.StatusCode);

        var secondRotation = await RefreshAsync(userClient, rotated.RefreshToken);
        Assert.False(string.IsNullOrWhiteSpace(secondRotation.AccessToken));

        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secondRotation.AccessToken);
        using var suggestResponse = await userClient.GetAsync("/api/v1/users/suggest?q=iva");
        Assert.Equal(HttpStatusCode.OK, suggestResponse.StatusCode);
        var suggestions = await suggestResponse.Content.ReadFromJsonAsync<List<SuggestDto>>(JsonOptions);
        Assert.NotNull(suggestions);
        Assert.Contains(suggestions, item => item.Email == email);

        using var lookupResponse = await userClient.GetAsync($"/api/v1/users?email={Uri.EscapeDataString(email)}");
        Assert.Equal(HttpStatusCode.OK, lookupResponse.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminTokens.AccessToken);
        using var deactivateResponse = await client.PatchAsJsonAsync(
            $"/api/v1/admin/users/{created.Id}",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);

        using var loginDeactivated = await userClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email, password = newPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, loginDeactivated.StatusCode);

        using var refreshDeactivated = await userClient.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refreshToken = secondRotation.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refreshDeactivated.StatusCode);

        using var deactivatedAvatar = await client.GetAsync($"/api/v1/users/{created.Id}/avatar");
        Assert.Equal(HttpStatusCode.OK, deactivatedAvatar.StatusCode);
        Assert.Equal("image/png", deactivatedAvatar.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>
    /// A system administrator cannot deactivate their own account or the last active administrator.
    /// </summary>
    [Fact]
    public async Task Deactivate_SelfOrLastSystemAdmin_ReturnsConflict()
    {
        using var client = _factory.CreateClient();
        var adminTokens = await LoginAsync(client, TasksApiWebApplicationFactory.AdminEmail, TasksApiWebApplicationFactory.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminTokens.AccessToken);

        using var meResponse = await client.GetAsync("/api/v1/auth/me");
        var adminMe = await meResponse.Content.ReadFromJsonAsync<MeDto>(JsonOptions);
        Assert.NotNull(adminMe);

        using var selfDeactivate = await client.PatchAsJsonAsync(
            $"/api/v1/admin/users/{adminMe.Id}",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.Conflict, selfDeactivate.StatusCode);

        using var stillActive = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, stillActive.StatusCode);
    }

    /// <summary>
    /// PATCH canCreateProjects lets a user create a project after the flag is enabled.
    /// </summary>
    [Fact]
    public async Task PatchCanCreateProjects_AllowsProjectCreation()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();
        var user = await CreateReadyUserWithoutProjectFlagAsync(adminClient, userClient);

        using var denied = await userClient.PostAsJsonAsync("/api/v1/projects", new { name = $"Denied-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        using var patch = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/users/{user.Id}",
            new { canCreateProjects = true });
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        var patched = await patch.Content.ReadFromJsonAsync<AdminUserFlagDto>(JsonOptions);
        Assert.NotNull(patched);
        Assert.True(patched.CanCreateProjects);

        using var meResponse = await userClient.GetAsync("/api/v1/auth/me");
        var me = await meResponse.Content.ReadFromJsonAsync<MeFlagDto>(JsonOptions);
        Assert.NotNull(me);
        Assert.True(me.CanCreateProjects);

        using var created = await userClient.PostAsJsonAsync("/api/v1/projects", new { name = $"Allowed-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    /// <summary>
    /// SystemAdmin can change a user email. Login uses the new email, the old email fails, and a duplicate email returns 409.
    /// </summary>
    [Fact]
    public async Task PatchEmail_UpdatesLoginAndRejectsDuplicate()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();
        using var otherClient = _factory.CreateClient();
        var user = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, userClient, "Changed12"));
        var other = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, otherClient, "Changed12"));

        var newEmail = $"renamed-{Guid.NewGuid():N}@example.com";
        using var patch = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/users/{user.Id}",
            new { email = newEmail });
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        var patched = await patch.Content.ReadFromJsonAsync<AdminUserDto>(JsonOptions);
        Assert.NotNull(patched);
        Assert.Equal(newEmail, patched.Email);

        using var oldLogin = await userClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = user.Email, password = "Changed12" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await ApiTestHelpers.LoginAsync(userClient, newEmail, "Changed12");
        Assert.False(string.IsNullOrWhiteSpace(newLogin.AccessToken));

        using var duplicate = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/users/{other.Id}",
            new { email = newEmail });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    /// <summary>
    /// SMTP failure prevents user creation and returns 503.
    /// </summary>
    [Fact]
    public async Task CreateUser_WhenSmtpFails_ReturnsServiceUnavailable()
    {
        using var client = _factory.CreateClient();
        var adminTokens = await LoginAsync(client, TasksApiWebApplicationFactory.AdminEmail, TasksApiWebApplicationFactory.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminTokens.AccessToken);

        _factory.Emails.Fail = true;
        try
        {
            var email = $"smtp-fail-{Guid.NewGuid():N}@example.com";
            using var createResponse = await client.PostAsJsonAsync(
                "/api/v1/admin/users",
                new { email, lastName = "Petrov", firstName = "Petr", canCreateProjects = false });
            Assert.Equal(HttpStatusCode.ServiceUnavailable, createResponse.StatusCode);

            using var lookup = await client.GetAsync($"/api/v1/users?email={Uri.EscapeDataString(email)}");
            Assert.Equal(HttpStatusCode.NotFound, lookup.StatusCode);
        }
        finally
        {
            _factory.Emails.Fail = false;
        }
    }

    private async Task<AdminUserDto> CreateReadyUserWithoutProjectFlagAsync(HttpClient adminClient, HttpClient userClient)
    {
        var adminTokens = await LoginAsync(adminClient, TasksApiWebApplicationFactory.AdminEmail, TasksApiWebApplicationFactory.AdminPassword);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminTokens.AccessToken);
        var email = $"flag-{Guid.NewGuid():N}@example.com";
        using var createResponse = await adminClient.PostAsJsonAsync(
            "/api/v1/admin/users",
            new { email, lastName = "Flagov", firstName = "Flag", canCreateProjects = false });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = JsonSerializer.Deserialize<AdminUserDto>(await createResponse.Content.ReadAsStringAsync(), JsonOptions);
        Assert.NotNull(created);
        var temporaryPassword = _factory.Emails.GetTemporaryPassword(email);
        var firstLogin = await LoginAsync(userClient, email, temporaryPassword);
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", firstLogin.AccessToken);
        using var change = await userClient.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new { currentPassword = temporaryPassword, newPassword = "Changed12" });
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        var ready = await LoginAsync(userClient, email, "Changed12");
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ready.AccessToken);
        return created;
    }

    private static async Task<TokenDto> LoginAsync(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        var tokens = JsonSerializer.Deserialize<TokenDto>(body, JsonOptions);
        Assert.NotNull(tokens);
        return tokens;
    }

    private static async Task<TokenDto> RefreshAsync(HttpClient client, string refreshToken)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        var tokens = JsonSerializer.Deserialize<TokenDto>(body, JsonOptions);
        Assert.NotNull(tokens);
        return tokens;
    }

    private sealed record TokenDto(string AccessToken, string RefreshToken, int ExpiresIn, string TokenType);

    private sealed record MeDto(Guid Id, string Email, bool MustChangePassword, bool IsSystemAdmin);

    private sealed record MeFlagDto(Guid Id, bool CanCreateProjects);

    private sealed record AdminUserDto(Guid Id, string Email, bool MustChangePassword);

    private sealed record AdminUserFlagDto(Guid Id, bool CanCreateProjects);

    private sealed record SuggestDto(Guid Id, string Email, string DisplayName, string AvatarUrl);
}
