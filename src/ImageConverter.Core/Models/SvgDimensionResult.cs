namespace ImageConverter.Core.Models;

public sealed record SvgDimensionResult(
    int Width,
    int Height,
    bool UsedFallbackCanvas,
    IReadOnlyList<string> Warnings);
