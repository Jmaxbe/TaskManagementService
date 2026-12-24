using System.Net;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for avatar upload, identicon fallback, limits, and admin changes.
/// </summary>
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AvatarIntegrationTests
{
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];

    private readonly TasksApiWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="AvatarIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">API host with PostgreSQL.</param>
    public AvatarIntegrationTests(TasksApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Uploads a custom avatar, reads it, then restores the identicon.
    /// </summary>
    [Fact]
    public async Task Avatar_UploadGetDelete_RestoresIdenticon()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();
        var user = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, userClient, "Changed12"));

        using var identiconResponse = await userClient.GetAsync($"/api/v1/users/{user.Id}/avatar");
        Assert.Equal(HttpStatusCode.OK, identiconResponse.StatusCode);
        Assert.Equal("image/png", identiconResponse.Content.Headers.ContentType?.MediaType);
        var identicon = await identiconResponse.Content.ReadAsByteArrayAsync();
        Assert.True(identicon.Length > 8);
        Assert.Equal(0x89, identicon[0]);

        using var uploadContent = ApiTestHelpers.CreateAvatarContent(JpegBytes, "image/jpeg", "avatar.jpg");
        using var uploadResponse = await userClient.PutAsync("/api/v1/auth/me/avatar", uploadContent);
        Assert.Equal(HttpStatusCode.NoContent, uploadResponse.StatusCode);

        using var customResponse = await userClient.GetAsync($"/api/v1/users/{user.Id}/avatar");
        Assert.Equal(HttpStatusCode.OK, customResponse.StatusCode);
        Assert.Equal("image/jpeg", customResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(JpegBytes, await customResponse.Content.ReadAsByteArrayAsync());

        using var deleteResponse = await userClient.DeleteAsync("/api/v1/auth/me/avatar");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var restoredResponse = await userClient.GetAsync($"/api/v1/users/{user.Id}/avatar");
        Assert.Equal("image/png", restoredResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(identicon, await restoredResponse.Content.ReadAsByteArrayAsync());
    }

    /// <summary>
    /// Rejects unsupported types and files larger than 2 MB.
    /// </summary>
    [Fact]
    public async Task Avatar_RejectsInvalidTypeAndOversize()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, userClient, "Changed12"));

        using var invalidContent = ApiTestHelpers.CreateAvatarContent("hello"u8.ToArray(), "text/plain", "note.txt");
        using var invalidResponse = await userClient.PutAsync("/api/v1/auth/me/avatar", invalidContent);
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);

        var oversized = new byte[(2 * 1024 * 1024) + 1];
        oversized[0] = 0xFF;
        oversized[1] = 0xD8;
        oversized[2] = 0xFF;
        using var oversizedContent = ApiTestHelpers.CreateAvatarContent(oversized, "image/jpeg", "big.jpg");
        using var oversizedResponse = await userClient.PutAsync("/api/v1/auth/me/avatar", oversizedContent);
        Assert.Equal(HttpStatusCode.BadRequest, oversizedResponse.StatusCode);
    }

    /// <summary>
    /// SystemAdmin can change another user's avatar; a regular user cannot.
    /// </summary>
    [Fact]
    public async Task Avatar_AdminCanChangeOtherUser_RegularUserDenied()
    {
        using var adminClient = _factory.CreateClient();
        using var ownerClient = _factory.CreateClient();
        using var otherClient = _factory.CreateClient();
        var owner = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12"));
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, otherClient, "Changed12"));

        using var adminUpload = ApiTestHelpers.CreateAvatarContent(PngBytes, "image/png", "admin.png");
        using var adminUploadResponse = await adminClient.PutAsync($"/api/v1/users/{owner.Id}/avatar", adminUpload);
        Assert.Equal(HttpStatusCode.NoContent, adminUploadResponse.StatusCode);

        using var getResponse = await ownerClient.GetAsync($"/api/v1/users/{owner.Id}/avatar");
        Assert.Equal("image/png", getResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await getResponse.Content.ReadAsByteArrayAsync());

        using var deniedUpload = ApiTestHelpers.CreateAvatarContent(JpegBytes, "image/jpeg", "hack.jpg");
        using var deniedResponse = await otherClient.PutAsync($"/api/v1/users/{owner.Id}/avatar", deniedUpload);
        Assert.Equal(HttpStatusCode.Forbidden, deniedResponse.StatusCode);

        using var deniedDelete = await otherClient.DeleteAsync($"/api/v1/users/{owner.Id}/avatar");
        Assert.Equal(HttpStatusCode.Forbidden, deniedDelete.StatusCode);

        using var adminDelete = await adminClient.DeleteAsync($"/api/v1/users/{owner.Id}/avatar");
        Assert.Equal(HttpStatusCode.NoContent, adminDelete.StatusCode);
    }
}
