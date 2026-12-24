using System.Net;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for the S3 avatar storage path against MinIO.
/// </summary>
[Collection(S3AvatarCollection.Name)]
[Trait("Category", "Integration")]
public sealed class S3AvatarIntegrationTests
{
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];

    private readonly S3AvatarWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="S3AvatarIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">API host with MinIO.</param>
    public S3AvatarIntegrationTests(S3AvatarWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Uploads a custom avatar to S3, reads it through the API, then restores the identicon.
    /// </summary>
    [Fact]
    public async Task Avatar_S3UploadGetDelete_RestoresIdenticon()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();
        var user = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, userClient, "Changed12"));

        using var identiconResponse = await userClient.GetAsync($"/api/v1/users/{user.Id}/avatar");
        Assert.Equal(HttpStatusCode.OK, identiconResponse.StatusCode);
        var identicon = await identiconResponse.Content.ReadAsByteArrayAsync();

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
}
