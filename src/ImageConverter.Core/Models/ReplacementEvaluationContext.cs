using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ReplacementEvaluationContext
{
    public required ImageFormat SourceFormat { get; init; }

    public long? SourceSizeBytes { get; init; }

    public long? OutputSizeBytes { get; init; }

    public bool OutputVerified { get; init; }

    public bool IsRawSource { get; init; }

    public bool IsAnimatedSource { get; init; }

    public bool WouldLoseAnimation { get; init; }

    public bool AnimationPreserved { get; init; }

    public bool WouldLoseTransparency { get; init; }

    public bool UnsafePath { get; init; }

    public bool IsCancellationRequested { get; init; }
}
