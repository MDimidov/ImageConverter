using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionPreset
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string Name { get; init; }

    public required string DisplayName { get; init; }

    public int Quality { get; init; }

    public ResizeSettings Resize { get; init; } = ResizeSettings.None;

    public MetadataPolicy MetadataPolicy { get; init; }

    public string? Description { get; init; }

    public bool IsBuiltIn { get; init; }

    public int SchemaVersion { get; init; } = 1;

    public ConversionSettings? Settings { get; init; }
}
