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
        Assert.Equal(AvatarFileRules.JpegContentType, Detect(JpegBytes()).ContentType);
        Assert.Equal(AvatarFileRules.PngContentType, Detect(PngBytes()).ContentType);
        Assert.Equal(AvatarFileRules.WebpContentType, Detect(WebpBytes()).ContentType);
    }

    /// <summary>
    /// Rejects empty content, oversized files, and unknown types.
    /// </summary>
    [Fact]
    public void Detect_RejectsInvalidFiles()
    {
        Assert.Throws<ValidationAppException>(() => Detect([]));
        Assert.Throws<ValidationAppException>(() => Detect("not-an-image"u8.ToArray()));

        var oversized = new byte[AvatarFileRules.MaxBytes + 1];
        oversized[0] = 0xFF;
        oversized[1] = 0xD8;
        oversized[2] = 0xFF;
        Assert.Throws<ValidationAppException>(() => Detect(oversized));
        Assert.Throws<ValidationAppException>(() =>
            AvatarFileRules.Detect(new AvatarFileCheck(JpegBytes(), MaxBytes: 4)));
    }

    private static AvatarFileKind Detect(byte[] content) =>
        AvatarFileRules.Detect(new AvatarFileCheck(content, AvatarFileRules.MaxBytes));

    private static byte[] JpegBytes() => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];

    private static byte[] PngBytes() => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static byte[] WebpBytes() =>
    [
        (byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P',
    ];
}
