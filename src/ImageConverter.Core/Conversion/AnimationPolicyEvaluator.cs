using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Conversion;

public static class AnimationPolicyEvaluator
{
    public static AnimationDecisionResult Evaluate(bool isAnimated, int frameCount, AnimationPolicy policy, bool outputSupportsAnimation)
    {
        if (!isAnimated || frameCount <= 1)
        {
            return new AnimationDecisionResult { RequestedPolicy = policy, EffectivePolicy = policy, IsAllowed = true, OutputSupportsAnimation = outputSupportsAnimation };
        }

        return policy switch
        {
            AnimationPolicy.KeepAnimation when outputSupportsAnimation => new AnimationDecisionResult
            {
                RequestedPolicy = policy, EffectivePolicy = policy, IsAllowed = true, AnimationPreserved = true, OutputSupportsAnimation = true
            },
            AnimationPolicy.KeepAnimation => Reject(policy, outputSupportsAnimation, "unsupported_animation_preserving_conversion", "The selected output/runtime cannot preserve animation."),
            AnimationPolicy.FirstFrameOnly => new AnimationDecisionResult
            {
                RequestedPolicy = policy, EffectivePolicy = policy, IsAllowed = true, AnimationLost = true,
                OutputSupportsAnimation = outputSupportsAnimation, WarningCode = AnimationWarningCode.AnimationDiscarded,
                Warning = $"The source contains {frameCount} frames. Only the first frame was exported, so the animation was removed."
            },
            AnimationPolicy.ExportFrames => new AnimationDecisionResult
            {
                RequestedPolicy = policy, EffectivePolicy = policy, IsAllowed = true, AnimationLost = true, FrameExportRequired = true,
                OutputSupportsAnimation = outputSupportsAnimation
            },
            AnimationPolicy.Reject => Reject(policy, outputSupportsAnimation, "animated_input_rejected", "Animated input was rejected by the selected policy."),
            _ => Reject(policy, outputSupportsAnimation, "invalid_animation_policy", "The animation policy is invalid.")
        };
    }

    private static AnimationDecisionResult Reject(AnimationPolicy policy, bool supported, string code, string reason) => new()
    {
        RequestedPolicy = policy, EffectivePolicy = policy, IsAllowed = false, OutputSupportsAnimation = supported,
        WarningCode = policy == AnimationPolicy.Reject ? AnimationWarningCode.AnimationRejected : AnimationWarningCode.AnimationEncoderUnavailable,
        RejectionCode = code, RejectionReason = reason
    };
}
