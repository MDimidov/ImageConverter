using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ReplacementEvaluationResult
{
    public required ReplacementDecision Decision { get; init; }

    public ReplacementFailureCode FailureCode { get; init; }

    public double? ReductionPercentage { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];

    public bool IsAllowed => Decision == ReplacementDecision.Allowed;
}
