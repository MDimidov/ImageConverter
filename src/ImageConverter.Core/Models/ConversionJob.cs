using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionJob
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string SourcePath { get; init; }

    public string FileName => Path.GetFileName(SourcePath);

    public ImageFormat SourceFormat { get; set; } = ImageFormat.Unknown;

    public ImageFormat OutputFormat { get; set; } = ImageFormat.WebP;

    public string AssignedPreset { get; set; } = "Balanced";

    public ConversionSettings Settings { get; set; } = new();

    public ConversionStatus Status { get; set; } = ConversionStatus.Pending;

    public long SourceSizeBytes { get; set; }

    public int? SourceWidth { get; set; }

    public int? SourceHeight { get; set; }

    public string? WarningOrError { get; set; }
}
