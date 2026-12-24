using Tasks.Api.Application.Avatars;
using Tasks.Api.Application.Exceptions;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for avatar file type and size rules.
/// </summary>
public sealed class AvatarFileRulesTests
{
    /// <summary>
    /// Detects JPEG, PNG, and WebP magic bytes.
    /// </summary>
    [Fact]
    public void Detect_AcceptsJpegPngAndWebp()
    {
        Assert.Equal(AvatarFileRules.JpegContentType, AvatarFileRules.Detect(JpegBytes()).ContentType);
        Assert.Equal(AvatarFileRules.PngContentType, AvatarFileRules.Detect(PngBytes()).ContentType);
        Assert.Equal(AvatarFileRules.WebpContentType, AvatarFileRules.Detect(WebpBytes()).ContentType);
    }

    /// <summary>
    /// Rejects empty content, oversized files, and unknown types.
    /// </summary>
    [Fact]
    public void Detect_RejectsInvalidFiles()
    {
        Assert.Throws<ValidationAppException>(() => AvatarFileRules.Detect([]));
        Assert.Throws<ValidationAppException>(() => AvatarFileRules.Detect("not-an-image"u8.ToArray()));

        var oversized = new byte[AvatarFileRules.MaxBytes + 1];
        oversized[0] = 0xFF;
        oversized[1] = 0xD8;
        oversized[2] = 0xFF;
        Assert.Throws<ValidationAppException>(() => AvatarFileRules.Detect(oversized));
    }

    private static byte[] JpegBytes() => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];

    private static byte[] PngBytes() => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static byte[] WebpBytes() =>
    [
        (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P',
    ];
}
