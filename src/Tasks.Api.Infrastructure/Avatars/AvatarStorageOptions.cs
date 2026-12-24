namespace Tasks.Api.Infrastructure.Avatars;

/// <summary>
/// Avatar storage configuration.
/// </summary>
public sealed class AvatarStorageOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "AvatarStorage";

    /// <summary>
    /// Gets or sets the provider name: <c>Local</c> or <c>S3</c>.
    /// </summary>
    public string Provider { get; set; } = "Local";

    /// <summary>
    /// Gets or sets the maximum avatar upload size in bytes.
    /// </summary>
    public int MaxBytes { get; set; } = 2 * 1024 * 1024;

    /// <summary>
    /// Gets or sets local storage options.
    /// </summary>
    public LocalAvatarStorageOptions Local { get; set; } = new();

    /// <summary>
    /// Gets or sets S3 storage options.
    /// </summary>
    public S3AvatarStorageOptions S3 { get; set; } = new();
}

/// <summary>
/// Local disk avatar storage options.
/// </summary>
public sealed class LocalAvatarStorageOptions
{
    /// <summary>
    /// Gets or sets the root directory for avatar files.
    /// </summary>
    public string RootPath { get; set; } = "data/avatars";
}

/// <summary>
/// S3-compatible avatar storage options.
/// </summary>
public sealed class S3AvatarStorageOptions
{
    /// <summary>
    /// Gets or sets the service endpoint, for example MinIO.
    /// </summary>
    public string Endpoint { get; set; } = "http://localhost:9000";

    /// <summary>
    /// Gets or sets the bucket name.
    /// </summary>
    public string Bucket { get; set; } = "avatars";

    /// <summary>
    /// Gets or sets the access key.
    /// </summary>
    public string AccessKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the secret key.
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether to use path-style URLs. Required for MinIO.
    /// </summary>
    public bool ForcePathStyle { get; set; } = true;
}
