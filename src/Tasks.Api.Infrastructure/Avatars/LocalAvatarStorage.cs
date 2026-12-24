using Microsoft.Extensions.Options;
using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Avatars;

/// <summary>
/// Stores avatar files on the local API disk.
/// </summary>
public sealed class LocalAvatarStorage : IAvatarStorage
{
    private readonly string _rootPath;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalAvatarStorage"/> class.
    /// </summary>
    /// <param name="options"><see cref="AvatarStorageOptions"/>.</param>
    public LocalAvatarStorage(IOptions<AvatarStorageOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _rootPath = Path.GetFullPath(options.Value.Local.RootPath);
    }

    /// <inheritdoc />
    public Task EnsureReadyAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(_rootPath);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task SaveAsync(AvatarSaveRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        Directory.CreateDirectory(_rootPath);
        var fullPath = Resolve(request.Path);
        var contentPath = fullPath + ".bin";
        var metaPath = fullPath + ".content-type";
        await File.WriteAllBytesAsync(contentPath, request.Content, cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(metaPath, request.ContentType, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<AvatarReadResult?> OpenReadAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Resolve(path);
        var contentPath = fullPath + ".bin";
        if (!File.Exists(contentPath))
        {
            return null;
        }

        var content = await File.ReadAllBytesAsync(contentPath, cancellationToken).ConfigureAwait(false);
        var metaPath = fullPath + ".content-type";
        var contentType = File.Exists(metaPath)
            ? (await File.ReadAllTextAsync(metaPath, cancellationToken).ConfigureAwait(false)).Trim()
            : "application/octet-stream";
        return new AvatarReadResult(content, contentType);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = Resolve(path);
        var contentPath = fullPath + ".bin";
        var metaPath = fullPath + ".content-type";
        if (File.Exists(contentPath))
        {
            File.Delete(contentPath);
        }

        if (File.Exists(metaPath))
        {
            File.Delete(metaPath);
        }

        return Task.CompletedTask;
    }

    private string Resolve(string path)
    {
        var fileName = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(fileName) || fileName != path)
        {
            throw new InvalidOperationException("Avatar path must be a file name.");
        }

        return Path.Combine(_rootPath, fileName);
    }
}
