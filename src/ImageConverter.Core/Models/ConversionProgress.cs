using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionProgress
{
    public ConversionStatus Status { get; init; }

    public string? Message { get; init; }

    public int? CurrentFrame { get; init; }

    public int? TotalFrames { get; init; }

    public RawProcessingMode? RawMode { get; init; }

    public ImageDimensions? SourceDimensions { get; init; }

    public ImageDimensions? RasterDimensions { get; init; }

    public OptimizationStage? OptimizationStage { get; init; }
    public int? AttemptNumber { get; init; }
    public int? MaximumAttempts { get; init; }
    public int? TrialQuality { get; init; }
    public ImageDimensions? TrialDimensions { get; init; }
    public long? TrialBytes { get; init; }
    public long? TargetBytes { get; init; }
    public long? BestCandidateBytes { get; init; }
    public int? DimensionStage { get; init; }
}
