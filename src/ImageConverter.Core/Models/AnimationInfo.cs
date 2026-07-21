namespace ImageConverter.Core.Models;

public sealed class AnimationInfo
{
    public bool IsAnimated { get; init; }
    public int FrameCount { get; init; } = 1;
    public IReadOnlyList<int> FrameDelaysMilliseconds { get; init; } = [];
    public int LoopCount { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public bool HasAlpha { get; init; }
    public long TotalDurationMilliseconds => FrameDelaysMilliseconds.Sum(delay => (long)delay);
}
