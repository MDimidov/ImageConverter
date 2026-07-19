using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionHistoryEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid JobId { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public required string SourceName { get; init; }
    public string? SourcePath { get; init; }
    public ImageFormat SourceFormat { get; init; }
    public string? OutputPath { get; init; }
    public ImageFormat OutputFormat { get; init; }
    public long SourceSizeBytes { get; init; }
    public long? OutputSizeBytes { get; init; }
    public double? ReductionPercentage { get; init; }
    public string? PresetName { get; init; }
    public OptimizationMode OptimizationMode { get; init; }
    public int? FinalQuality { get; init; }
    public int? FinalWidth { get; init; }
    public int? FinalHeight { get; init; }
    public ConversionStatus Status { get; init; }
    public string? Warnings { get; init; }
    public string? FailureCode { get; init; }
    public long DurationMilliseconds { get; init; }
    public bool ReplacementOccurred { get; init; }
    public bool BackupOccurred { get; init; }
}

public sealed class HistoryOptions
{
    public bool Enabled { get; init; } = true;
    public int MaximumEntries { get; init; } = 1000;
    public int RetentionDays { get; init; } = 90;
    public bool StoreFullPaths { get; init; }
    public HistoryOptions Sanitize() => new() { Enabled = Enabled, MaximumEntries = Math.Clamp(MaximumEntries, 1, 100_000), RetentionDays = Math.Clamp(RetentionDays, 1, 3650), StoreFullPaths = StoreFullPaths };
}

public sealed class HistoryQuery
{
    public HistoryStatusFilter Status { get; init; }
    public ImageFormat? SourceFormat { get; init; }
    public ImageFormat? OutputFormat { get; init; }
    public string? SearchText { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public int Limit { get; init; } = 1000;
}
