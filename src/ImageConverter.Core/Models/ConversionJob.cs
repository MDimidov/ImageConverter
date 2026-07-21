using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionJob
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string SourcePath { get; init; }

    public string FileName => Path.GetFileName(SourcePath);

    public ImageFormat SourceFormat { get; set; } = ImageFormat.Unknown;

    public ImageFormat OutputFormat { get; set; } = ImageFormat.Jpeg;

    public string AssignedPreset { get; set; } = "Balanced";

    public ConversionSettings Settings { get; set; } = new();

    public ConversionStatus Status { get; set; } = ConversionStatus.Pending;

    public long SourceSizeBytes { get; set; }

    public int? SourceWidth { get; set; }

    public int? SourceHeight { get; set; }

    public string? DestinationPath { get; set; }

    public long? OutputSizeBytes { get; set; }

    public double? ReductionPercentage { get; set; }

    public int? OutputWidth { get; set; }

    public int? OutputHeight { get; set; }

    public bool HasTransparency { get; set; }

    public bool IsAnimated { get; set; }

    public bool IsRaw { get; set; }

    public RawImageInfo? RawInfo { get; set; }

    public int FrameCount { get; set; } = 1;

    public IReadOnlyList<int> FrameDelaysMilliseconds { get; set; } = [];

    public int LoopCount { get; set; }

    public AnimationPolicy AnimationPolicy { get; set; } = AnimationPolicy.Reject;

    public bool AnimationPreserved { get; set; }

    public bool AnimationDiscarded { get; set; }

    public IReadOnlyList<string> ExportedFramePaths { get; set; } = [];

    public string? FrameExportDirectory { get; set; }

    public string? BackupPath { get; set; }

    public bool ReplacementPerformed { get; set; }

    public ReplacementDecision ReplacementDecision { get; set; } = ReplacementDecision.NotRequested;

    public string? WarningOrError { get; set; }

    public OptimizationResult? Optimization { get; set; }
}
