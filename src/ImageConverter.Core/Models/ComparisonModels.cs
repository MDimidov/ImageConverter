namespace ImageConverter.Core.Models;

public sealed class ComparisonRequest { public required string SourcePath { get; init; } public required string OutputPath { get; init; } public int MaximumDimension { get; init; } = 2048; public bool RawEmbeddedPreview { get; init; } public bool StaticAnimationFrame { get; init; } }
public sealed class ComparisonPreview : IDisposable
{
    public required byte[] SourceBytes { get; init; }
    public required byte[] OutputBytes { get; init; }
    public ImageDimensions SourceDimensions { get; init; }
    public ImageDimensions OutputDimensions { get; init; }
    public IReadOnlyList<string> Labels { get; init; } = [];
    public void Dispose() { }
}
public sealed class ComparisonState
{
    public bool IsAvailable { get; init; }
    public double Zoom { get; init; } = 1;
    public double PanX { get; init; }
    public double PanY { get; init; }
    public static bool CanCompare(ConversionJob job) => job.Status is Enums.ConversionStatus.Completed or Enums.ConversionStatus.CompletedWithWarning && !string.IsNullOrWhiteSpace(job.DestinationPath);
    public ComparisonState Synchronize(double zoom, double panX, double panY) => new() { IsAvailable = IsAvailable, Zoom = Math.Clamp(zoom, .1, 16), PanX = panX, PanY = panY };
}
