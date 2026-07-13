using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionPreset
{
    public required string Name { get; init; }

    public required string DisplayName { get; init; }

    public int Quality { get; init; }

    public ResizeSettings Resize { get; init; } = ResizeSettings.None;

    public MetadataPolicy MetadataPolicy { get; init; }
}
