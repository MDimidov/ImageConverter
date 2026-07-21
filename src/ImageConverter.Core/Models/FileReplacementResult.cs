using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class FileReplacementResult
{
    public required bool Success { get; init; }

    public required ReplacementDecision Decision { get; init; }

    public ReplacementFailureCode FailureCode { get; init; }

    public string? OriginalPath { get; init; }

    public string? FinalPath { get; init; }

    public string? BackupPath { get; init; }

    public string? ErrorMessage { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
