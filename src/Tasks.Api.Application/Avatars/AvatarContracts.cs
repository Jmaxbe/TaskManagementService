namespace Tasks.Api.Application.Avatars;

/// <summary>
/// Uploaded avatar payload.
/// </summary>
/// <param name="Content">File bytes.</param>
/// <param name="ContentType">Declared MIME type.</param>
/// <param name="FileName">Original file name.</param>
public sealed record UploadAvatarRequest(byte[] Content, string? ContentType, string? FileName);

/// <summary>
/// Avatar bytes ready to stream to the client.
/// </summary>
/// <param name="Content">File bytes.</param>
/// <param name="ContentType">MIME type.</param>
public sealed record AvatarContentResponse(byte[] Content, string ContentType);
