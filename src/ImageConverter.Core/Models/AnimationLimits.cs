namespace ImageConverter.Core.Models;

public sealed class AnimationLimits
{
    public int MaximumFrameCount { get; init; } = 1000;
    public long MaximumTotalFramePixels { get; init; } = 500_000_000;
    public int MaximumOutputFrameCount { get; init; } = 1000;
    public long MaximumDurationMilliseconds { get; init; } = 86_400_000;

    public AnimationLimits Sanitize() => new()
    {
        MaximumFrameCount = MaximumFrameCount is > 0 and <= 100_000 ? MaximumFrameCount : 1000,
        MaximumTotalFramePixels = MaximumTotalFramePixels is > 0 and <= 50_000_000_000 ? MaximumTotalFramePixels : 500_000_000,
        MaximumOutputFrameCount = MaximumOutputFrameCount is > 0 and <= 100_000 ? MaximumOutputFrameCount : 1000,
        MaximumDurationMilliseconds = MaximumDurationMilliseconds is > 0 and <= 604_800_000 ? MaximumDurationMilliseconds : 86_400_000
    };
}
