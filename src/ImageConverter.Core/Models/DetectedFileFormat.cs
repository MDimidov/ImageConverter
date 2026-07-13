using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class DetectedFileFormat
{
    public required ImageFormat Format { get; init; }

    public required bool IsSupported { get; init; }

    public string? Extension { get; init; }

    public string? Warning { get; init; }

    public bool HasExtensionMismatch => !string.IsNullOrWhiteSpace(Warning);
}
