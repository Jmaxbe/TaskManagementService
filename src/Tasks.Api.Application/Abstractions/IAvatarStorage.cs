namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Stores custom avatar files on local disk or S3-compatible storage.
/// </summary>
public interface IAvatarStorage
{
    /// <summary>
    /// Ensures the storage backend is ready, creating a bucket when required.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when storage is ready.</returns>
    Task EnsureReadyAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves avatar bytes.
    /// </summary>
    /// <param name="request"><see cref="AvatarSaveRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the file is stored.</returns>
    Task SaveAsync(AvatarSaveRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Opens a stored avatar for reading.
    /// </summary>
    /// <param name="path">Storage path.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Avatar content, or <see langword="null"/> when missing.</returns>
    Task<AvatarReadResult?> OpenReadAsync(string path, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a stored avatar if it exists.
    /// </summary>
    /// <param name="path">Storage path.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when deletion finishes.</returns>
    Task DeleteAsync(string path, CancellationToken cancellationToken);
}

/// <summary>
/// Request to save an avatar file.
/// </summary>
/// <param name="Path">Storage path.</param>
/// <param name="Content">File bytes.</param>
/// <param name="ContentType">MIME type.</param>
public sealed record AvatarSaveRequest(string Path, byte[] Content, string ContentType);

/// <summary>
/// Avatar file opened from storage.
/// </summary>
/// <param name="Content">File bytes.</param>
/// <param name="ContentType">MIME type.</param>
public sealed record AvatarReadResult(byte[] Content, string ContentType);
