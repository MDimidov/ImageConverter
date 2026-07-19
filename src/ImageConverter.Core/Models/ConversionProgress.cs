using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionProgress
{
    public ConversionStatus Status { get; init; }

    public string? Message { get; init; }

    public int? CurrentFrame { get; init; }

    public int? TotalFrames { get; init; }
}
