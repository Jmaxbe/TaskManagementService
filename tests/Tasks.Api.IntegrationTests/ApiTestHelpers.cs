using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Shared helpers for Tasks.Api integration tests.
/// </summary>
internal static class ApiTestHelpers
{
    /// <summary>
    /// JSON options used by integration tests.
    /// </summary>
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>
    /// Logs in and returns the token pair.
    /// </summary>
    /// <param name="client">HTTP client.</param>
    /// <param name="email">Account email.</param>
    /// <param name="password">Account password.</param>
    /// <returns>Issued tokens.</returns>
    public static async Task<TokenDto> LoginAsync(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        var tokens = JsonSerializer.Deserialize<TokenDto>(body, JsonOptions);
        Assert.NotNull(tokens);
        return tokens;
    }

    /// <summary>
    /// Sets a bearer token on the client.
    /// </summary>
    /// <param name="client">HTTP client.</param>
    /// <param name="accessToken">JWT access token.</param>
    public static void UseBearer(HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    /// <summary>
    /// Creates a user as admin, completes first login password change, and returns the ready account.
    /// </summary>
    /// <param name="request">Factory, clients, and password.</param>
    /// <returns>Created user account.</returns>
    public static async Task<ReadyUser> CreateReadyUserAsync(CreateReadyUserRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var adminTokens = await LoginAsync(
            request.AdminClient,
            TasksApiWebApplicationFactory.AdminEmail,
            TasksApiWebApplicationFactory.AdminPassword);
        UseBearer(request.AdminClient, adminTokens.AccessToken);

        var email = $"user-{Guid.NewGuid():N}@example.com";
        using var createResponse = await request.AdminClient.PostAsJsonAsync(
            "/api/v1/admin/users",
            new { email, lastName = "Testov", firstName = "Test", canCreateProjects = request.CanCreateProjects });
        var createBody = await createResponse.Content.ReadAsStringAsync();
        Assert.True(createResponse.IsSuccessStatusCode, createBody);
        var created = JsonSerializer.Deserialize<AdminUserDto>(createBody, JsonOptions);
        Assert.NotNull(created);

        var temporaryPassword = request.Factory.Emails.GetTemporaryPassword(email);
        var firstLogin = await LoginAsync(request.UserClient, email, temporaryPassword);
        UseBearer(request.UserClient, firstLogin.AccessToken);
        using var changeResponse = await request.UserClient.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new { currentPassword = temporaryPassword, newPassword = request.NewPassword });
        Assert.Equal(System.Net.HttpStatusCode.NoContent, changeResponse.StatusCode);

        var readyLogin = await LoginAsync(request.UserClient, email, request.NewPassword);
        UseBearer(request.UserClient, readyLogin.AccessToken);
        return new ReadyUser(created.Id, email, request.NewPassword, readyLogin);
    }

    /// <summary>
    /// Builds multipart avatar content.
    /// </summary>
    /// <param name="bytes">File bytes.</param>
    /// <param name="contentType">Declared content type.</param>
    /// <param name="fileName">File name.</param>
    /// <returns>Multipart content.</returns>
    public static MultipartFormDataContent CreateAvatarContent(byte[] bytes, string contentType, string fileName)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "file", fileName);
        return content;
    }
}

/// <summary>
/// Token pair returned by login and refresh.
/// </summary>
/// <param name="AccessToken">JWT access token.</param>
/// <param name="RefreshToken">Refresh token.</param>
/// <param name="ExpiresIn">Access token lifetime in seconds.</param>
/// <param name="TokenType">Token type.</param>
public sealed record TokenDto(string AccessToken, string RefreshToken, int ExpiresIn, string TokenType);

/// <summary>
/// Admin user payload used by tests.
/// </summary>
/// <param name="Id">User identifier.</param>
/// <param name="Email">Email address.</param>
/// <param name="MustChangePassword">Password-change flag.</param>
public sealed record AdminUserDto(Guid Id, string Email, bool MustChangePassword);

/// <summary>
/// Request to create a user that has already changed the temporary password.
/// </summary>
/// <param name="Factory">API factory.</param>
/// <param name="AdminClient">Admin HTTP client.</param>
/// <param name="UserClient">User HTTP client.</param>
/// <param name="NewPassword">Password to set after first login.</param>
/// <param name="CanCreateProjects">Whether the created user may create projects.</param>
public sealed record CreateReadyUserRequest(
    TasksApiWebApplicationFactory Factory,
    HttpClient AdminClient,
    HttpClient UserClient,
    string NewPassword,
    bool CanCreateProjects = false);

/// <summary>
/// User that completed the first-login password change.
/// </summary>
/// <param name="Id">User identifier.</param>
/// <param name="Email">Email address.</param>
/// <param name="Password">Current password.</param>
/// <param name="Tokens">Current token pair.</param>
public sealed record ReadyUser(Guid Id, string Email, string Password, TokenDto Tokens);
