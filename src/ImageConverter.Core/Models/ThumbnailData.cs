namespace ImageConverter.Core.Models;

public sealed class ThumbnailData
{
    public byte[]? Bytes { get; init; }

    public string? MimeType { get; init; }

    public bool IsPlaceholder { get; init; }
}
