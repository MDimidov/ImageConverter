using ImageConverter.Core.Enums;
using ImageConverter.Core.Conversion;

namespace ImageConverter.Core.Models;

public sealed class TargetFileSizeSettings
{
    public bool Enabled { get; init; }
    public long TargetBytes { get; init; } = 512 * 1024;
    public TargetSizePolicy Policy { get; init; } = TargetSizePolicy.BestEffort;
    public int MinimumQuality { get; init; } = 35;
    public int MaximumQuality { get; init; } = 95;
    public int MaximumAttempts { get; init; } = 10;
    public bool AllowDimensionReduction { get; init; }
    public int MinimumLongEdgePixels { get; init; } = 640;
    public double DimensionReductionStep { get; init; } = 0.90;
    public double AcceptableUndershootRatio { get; init; } = 0.85;
    public int MaximumDimensionStages { get; init; } = 5;
    public int MaximumTotalAttempts { get; init; } = 50;
    public int TimeoutSeconds { get; init; } = 120;

    public TargetFileSizeSettings Sanitize() => TargetSizeValidator.Sanitize(this);
}

public sealed record OptimizationRequest(ImageFormat OutputFormat, ImageDimensions OriginalDimensions, TargetFileSizeSettings Settings, bool IsAnimated, AnimationPolicy AnimationPolicy, bool EncoderAvailable);
public sealed record OptimizationAttempt(int Number, int DimensionStage, int Quality, ImageDimensions Dimensions, long Bytes, string? CandidatePath = null);
public sealed record OptimizationPlan(int MinimumQuality, int MaximumQuality, int MaximumQualityAttempts, int MaximumDimensionStages, int MaximumTotalAttempts, TimeSpan Timeout);
public sealed record DimensionReductionDecision(bool ShouldReduce, ImageDimensions Dimensions, OptimizationFailureCode FailureCode = OptimizationFailureCode.None);
public sealed class TargetSizeValidationResult { public bool IsValid => FailureCode == OptimizationFailureCode.None; public OptimizationFailureCode FailureCode { get; init; } public string? Message { get; init; } }
public sealed class OptimizationResult
{
    public long TargetBytes { get; init; }
    public long FinalBytes { get; init; }
    public bool TargetAchieved { get; init; }
    public bool HardLimitSatisfied { get; init; }
    public int? FinalQuality { get; init; }
    public ImageDimensions FinalDimensions { get; init; }
    public int AttemptCount { get; init; }
    public bool DimensionsReduced { get; init; }
    public ImageDimensions OriginalDimensions { get; init; }
    public OptimizationAttempt? BestCandidate { get; init; }
    public IReadOnlyList<OptimizationAttempt> Attempts { get; init; } = [];
    public IReadOnlyList<OptimizationWarningCode> WarningCodes { get; init; } = [];
    public OptimizationFailureCode FailureCode { get; init; }
    public TimeSpan Elapsed { get; init; }
}
