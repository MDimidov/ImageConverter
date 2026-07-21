using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionResult
{
    public bool Success { get; init; }

    public bool Skipped { get; init; }

    public string? OutputPath { get; init; }

    public long? OutputSizeBytes { get; init; }

    public double? ReductionPercentage { get; init; }

    public int? OutputWidth { get; init; }

    public int? OutputHeight { get; init; }

    public string? ErrorCode { get; init; }

    public string? ErrorMessage { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];

    public bool AnimationPreserved { get; init; }

    public bool AnimationDiscarded { get; init; }

    public int SourceFrameCount { get; init; } = 1;

    public IReadOnlyList<string> ExportedFramePaths { get; init; } = [];

    public string? FrameExportDirectory { get; init; }

    public bool ReplacementRequested { get; init; }

    public bool ReplacementPerformed { get; init; }

    public ReplacementDecision ReplacementDecision { get; init; } = ReplacementDecision.NotRequested;

    public string? ReplacementMessage { get; init; }

    public string? BackupPath { get; init; }

    public string? OriginalPath { get; init; }

    public string? FinalPath { get; init; }

    public OptimizationResult? Optimization { get; init; }

    public static ConversionResult NotImplemented() => new()
    {
        Skipped = true,
        ErrorCode = "not_implemented",
        ErrorMessage = "Conversion is not implemented in Phase 1."
    };
}
