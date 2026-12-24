namespace Tasks.Api.Application.Avatars;

/// <summary>
/// Avatar upload limits loaded from configuration.
/// </summary>
public sealed class AvatarUploadOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "AvatarStorage";

    /// <summary>
    /// Default maximum avatar size in bytes (2 MB).
    /// </summary>
    public const int DefaultMaxBytes = 2 * 1024 * 1024;

    /// <summary>
    /// Gets or sets the maximum avatar size in bytes.
    /// </summary>
    public int MaxBytes { get; set; } = DefaultMaxBytes;
}
