using Tasks.Api.Application.Exceptions;

namespace Tasks.Api.Application.Avatars;

/// <summary>
/// Validates uploaded avatar files: JPEG, PNG, or WebP, max 2 MB.
/// </summary>
public static class AvatarFileRules
{
    /// <summary>
    /// Maximum avatar size in bytes (2 MB).
    /// </summary>
    public const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>
    /// JPEG content type.
    /// </summary>
    public const string JpegContentType = "image/jpeg";

    /// <summary>
    /// PNG content type.
    /// </summary>
    public const string PngContentType = "image/png";

    /// <summary>
    /// WebP content type.
    /// </summary>
    public const string WebpContentType = "image/webp";

    /// <summary>
    /// Validates size and magic bytes, returning the detected content type and file extension.
    /// </summary>
    /// <param name="request">File bytes and configured size limit.</param>
    /// <returns>Detected type and extension.</returns>
    public static AvatarFileKind Detect(AvatarFileCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Content);
        var content = request.Content;
        var maxBytes = request.MaxBytes > 0 ? request.MaxBytes : MaxBytes;
        if (content.Length == 0)
        {
            throw new ValidationAppException("file", "Avatar file is required.");
        }

        if (content.Length > maxBytes)
        {
            throw new ValidationAppException("file", $"Avatar file must be at most {maxBytes} bytes.");
        }

        if (IsJpeg(content))
        {
            return new AvatarFileKind(JpegContentType, ".jpg");
        }

        if (IsPng(content))
        {
            return new AvatarFileKind(PngContentType, ".png");
        }

        if (IsWebp(content))
        {
            return new AvatarFileKind(WebpContentType, ".webp");
        }

        throw new ValidationAppException("file", "Avatar must be a JPEG, PNG, or WebP image.");
    }

    private static bool IsJpeg(byte[] content) =>
        content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF;

    private static bool IsPng(byte[] content) =>
        content.Length >= 8
        && content[0] == 0x89
        && content[1] == 0x50
        && content[2] == 0x4E
        && content[3] == 0x47
        && content[4] == 0x0D
        && content[5] == 0x0A
        && content[6] == 0x1A
        && content[7] == 0x0A;

    private static bool IsWebp(byte[] content) =>
        content.Length >= 12
        && content[0] == (byte)'R'
        && content[1] == (byte)'I'
        && content[2] == (byte)'F'
        && content[3] == (byte)'F'
        && content[8] == (byte)'W'
        && content[9] == (byte)'E'
        && content[10] == (byte)'B'
        && content[11] == (byte)'P';
}

/// <summary>
/// Detected avatar file kind.
/// </summary>
/// <param name="ContentType">MIME type.</param>
/// <param name="Extension">File extension including the dot.</param>
public sealed record AvatarFileKind(string ContentType, string Extension);

/// <summary>
/// Avatar file validation input.
/// </summary>
/// <param name="Content">File bytes.</param>
/// <param name="MaxBytes">Maximum allowed size in bytes.</param>
public sealed record AvatarFileCheck(byte[] Content, int MaxBytes);
