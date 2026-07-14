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

    public static ConversionResult NotImplemented() => new()
    {
        Skipped = true,
        ErrorCode = "not_implemented",
        ErrorMessage = "Conversion is not implemented in Phase 1."
    };
}
