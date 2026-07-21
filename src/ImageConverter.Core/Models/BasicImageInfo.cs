using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class BasicImageInfo
{
    public required string Path { get; init; }

    public required string FileName { get; init; }

    public required ImageFormat Format { get; init; }

    public required long FileSizeBytes { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }

    public bool IsSupported { get; init; }

    public AnimationInfo Animation { get; init; } = new();

    public bool HasTransparency { get; init; }

    public RawImageInfo? RawInfo { get; init; }

    public string? WarningOrError { get; init; }
}
