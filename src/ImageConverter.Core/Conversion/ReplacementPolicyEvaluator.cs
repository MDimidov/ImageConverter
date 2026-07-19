using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;
using ImageConverter.Core.Validation;

namespace ImageConverter.Core.Conversion;

public sealed class ReplacementPolicyEvaluator
{
    public ReplacementEvaluationResult Evaluate(ReplacementPolicy policy, ReplacementEvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(context);

        if (!policy.ReplaceOriginal)
        {
            return Reject(ReplacementDecision.NotRequested);
        }

        if (context.IsCancellationRequested)
        {
            return Reject(ReplacementDecision.RejectedCancelled, ReplacementFailureCode.Cancelled);
        }

        if (policy.MinimumReductionPercentage is < 0 or > 100)
        {
            return Reject(ReplacementDecision.Failed, ReplacementFailureCode.InvalidPolicy);
        }

        if (context.UnsafePath)
        {
            return Reject(ReplacementDecision.RejectedUnsafePath, ReplacementFailureCode.UnsafePath);
        }

        if (context.IsRawSource || OutputFormatRules.IsRaw(context.SourceFormat))
        {
            return Reject(ReplacementDecision.RejectedRawSource, ReplacementFailureCode.RawSourceRejected);
        }

        if (context.SourceFormat == ImageFormat.Svg)
        {
            return Reject(ReplacementDecision.RejectedUnsupportedSource, ReplacementFailureCode.UnsupportedSourceFormat);
        }

        if (!OutputFormatRules.IsSupportedSourceFormat(context.SourceFormat))
        {
            return Reject(ReplacementDecision.RejectedUnsupportedSource, ReplacementFailureCode.UnsupportedSourceFormat);
        }

        if (!context.OutputVerified)
        {
            return Reject(ReplacementDecision.RejectedVerificationFailure, ReplacementFailureCode.VerificationFailed);
        }

        if (context.WouldLoseAnimation && !policy.AllowAnimationLoss)
        {
            return Reject(ReplacementDecision.RejectedAnimationLoss, ReplacementFailureCode.AnimationLossRejected);
        }

        if (context.IsAnimatedSource && !context.AnimationPreserved && !policy.AllowAnimationLoss)
        {
            return Reject(ReplacementDecision.RejectedAnimationLoss, ReplacementFailureCode.AnimationLossRejected);
        }

        if (context.WouldLoseTransparency && !policy.AllowTransparencyLoss)
        {
            return Reject(ReplacementDecision.RejectedTransparencyLoss, ReplacementFailureCode.TransparencyLossRejected);
        }

        if (context.SourceSizeBytes is null)
        {
            return Reject(ReplacementDecision.Failed, ReplacementFailureCode.MissingSourceSize);
        }

        if (context.SourceSizeBytes <= 0)
        {
            return Reject(ReplacementDecision.Failed, ReplacementFailureCode.ZeroByteSource);
        }

        if (context.OutputSizeBytes is null)
        {
            return Reject(ReplacementDecision.Failed, ReplacementFailureCode.MissingOutputSize);
        }

        if (context.OutputSizeBytes <= 0)
        {
            return Reject(ReplacementDecision.RejectedVerificationFailure, ReplacementFailureCode.ZeroByteOutput);
        }

        var reduction = ConversionMath.CalculateReductionPercentage(context.SourceSizeBytes.Value, context.OutputSizeBytes.Value);
        if (policy.ReplaceOnlyIfSmaller && context.OutputSizeBytes.Value >= context.SourceSizeBytes.Value)
        {
            return Reject(ReplacementDecision.RejectedOutputNotSmaller, ReplacementFailureCode.None, reduction);
        }

        if (reduction < policy.MinimumReductionPercentage)
        {
            return Reject(ReplacementDecision.RejectedMinimumReductionNotReached, ReplacementFailureCode.None, reduction);
        }

        return new ReplacementEvaluationResult
        {
            Decision = ReplacementDecision.Allowed,
            ReductionPercentage = reduction
        };
    }

    private static ReplacementEvaluationResult Reject(
        ReplacementDecision decision,
        ReplacementFailureCode failureCode = ReplacementFailureCode.None,
        double? reduction = null) => new()
        {
            Decision = decision,
            FailureCode = failureCode,
            ReductionPercentage = reduction
        };
}
