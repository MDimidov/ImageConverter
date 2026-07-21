using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class AnimationDecisionResult
{
    public required AnimationPolicy RequestedPolicy { get; init; }
    public required AnimationPolicy EffectivePolicy { get; init; }
    public bool IsAllowed { get; init; }
    public bool AnimationPreserved { get; init; }
    public bool AnimationLost { get; init; }
    public bool FrameExportRequired { get; init; }
    public bool OutputSupportsAnimation { get; init; }
    public AnimationWarningCode WarningCode { get; init; }
    public string? Warning { get; init; }
    public string? RejectionCode { get; init; }
    public string? RejectionReason { get; init; }
}
