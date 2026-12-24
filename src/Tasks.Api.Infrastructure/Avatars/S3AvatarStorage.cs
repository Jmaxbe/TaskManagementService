using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using Microsoft.Extensions.Options;
using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Avatars;

/// <summary>
/// Stores avatar files in S3-compatible storage. Creates the bucket at startup if missing.
/// </summary>
public sealed class S3AvatarStorage : IAvatarStorage, IDisposable
{
    private readonly IAmazonS3 _client;
    private readonly string _bucket;

    /// <summary>
    /// Initializes a new instance of the <see cref="S3AvatarStorage"/> class.
    /// </summary>
    /// <param name="options"><see cref="AvatarStorageOptions"/>.</param>
    public S3AvatarStorage(IOptions<AvatarStorageOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var s3 = options.Value.S3;
        _bucket = s3.Bucket;
        var config = new AmazonS3Config
        {
            ServiceURL = s3.Endpoint,
            ForcePathStyle = s3.ForcePathStyle,
            AuthenticationRegion = "us-east-1",
        };
        _client = new AmazonS3Client(new BasicAWSCredentials(s3.AccessKey, s3.SecretKey), config);
    }

    /// <inheritdoc />
    public async Task EnsureReadyAsync(CancellationToken cancellationToken)
    {
        var exists = await AmazonS3Util.DoesS3BucketExistV2Async(_client, _bucket).ConfigureAwait(false);
        if (!exists)
        {
            await _client.PutBucketAsync(new PutBucketRequest { BucketName = _bucket }, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(AvatarSaveRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var stream = new MemoryStream(request.Content, writable: false);
        var put = new PutObjectRequest
        {
            BucketName = _bucket,
            Key = request.Path,
            InputStream = stream,
            ContentType = request.ContentType,
            AutoCloseStream = false,
        };
        await _client.PutObjectAsync(put, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<AvatarReadResult?> OpenReadAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            using var response = await _client.GetObjectAsync(_bucket, path, cancellationToken).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            await response.ResponseStream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            var contentType = string.IsNullOrWhiteSpace(response.Headers.ContentType)
                ? "application/octet-stream"
                : response.Headers.ContentType;
            return new AvatarReadResult(buffer.ToArray(), contentType);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await _client.DeleteObjectAsync(_bucket, path, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _client.Dispose();
    }
}
