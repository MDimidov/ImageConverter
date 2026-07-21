using ImageConverter.Core.Conversion;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Tests;

public sealed class ReplacementPolicyEvaluatorTests
{
    private readonly ReplacementPolicyEvaluator _evaluator = new();

    [Fact]
    public void Replacement_disabled_returns_not_requested()
    {
        var result = _evaluator.Evaluate(new ReplacementPolicy(), Context(100, 50));

        Assert.Equal(ReplacementDecision.NotRequested, result.Decision);
    }

    [Fact]
    public void Output_smaller_is_allowed()
    {
        var result = _evaluator.Evaluate(new ReplacementPolicy { ReplaceOriginal = true }, Context(100, 50));

        Assert.Equal(ReplacementDecision.Allowed, result.Decision);
        Assert.Equal(50, result.ReductionPercentage);
    }

    [Theory]
    [InlineData(100, 100)]
    [InlineData(100, 101)]
    public void Equal_or_larger_output_is_rejected(long source, long output)
    {
        var result = _evaluator.Evaluate(new ReplacementPolicy { ReplaceOriginal = true }, Context(source, output));

        Assert.Equal(ReplacementDecision.RejectedOutputNotSmaller, result.Decision);
    }

    [Fact]
    public void Minimum_reduction_must_be_reached()
    {
        var result = _evaluator.Evaluate(
            new ReplacementPolicy { ReplaceOriginal = true, MinimumReductionPercentage = 20 },
            Context(100, 85));

        Assert.Equal(ReplacementDecision.RejectedMinimumReductionNotReached, result.Decision);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Invalid_percentage_fails(double percentage)
    {
        var result = _evaluator.Evaluate(
            new ReplacementPolicy { ReplaceOriginal = true, MinimumReductionPercentage = percentage },
            Context(100, 50));

        Assert.Equal(ReplacementDecision.Failed, result.Decision);
        Assert.Equal(ReplacementFailureCode.InvalidPolicy, result.FailureCode);
    }

    [Fact]
    public void Zero_byte_source_fails()
    {
        var result = _evaluator.Evaluate(new ReplacementPolicy { ReplaceOriginal = true }, Context(0, 1));

        Assert.Equal(ReplacementFailureCode.ZeroByteSource, result.FailureCode);
    }

    [Fact]
    public void Raw_source_is_allowed_when_verified_and_smaller()
    {
        var result = _evaluator.Evaluate(
            new ReplacementPolicy { ReplaceOriginal = true },
            Context(100, 50, isRawSource: true));

        Assert.Equal(ReplacementDecision.Allowed, result.Decision);
    }

    [Fact]
    public void Animation_loss_can_be_explicitly_allowed()
    {
        var result = _evaluator.Evaluate(
            new ReplacementPolicy { ReplaceOriginal = true, AllowAnimationLoss = true },
            Context(100, 50, isAnimatedSource: true));

        Assert.Equal(ReplacementDecision.Allowed, result.Decision);
    }

    [Fact]
    public void Transparency_loss_is_rejected_by_default()
    {
        var result = _evaluator.Evaluate(
            new ReplacementPolicy { ReplaceOriginal = true },
            Context(100, 50, wouldLoseTransparency: true));

        Assert.Equal(ReplacementDecision.RejectedTransparencyLoss, result.Decision);
    }

    [Fact]
    public void Transparency_loss_can_be_explicitly_allowed()
    {
        var result = _evaluator.Evaluate(
            new ReplacementPolicy { ReplaceOriginal = true, AllowTransparencyLoss = true },
            Context(100, 50, wouldLoseTransparency: true));

        Assert.Equal(ReplacementDecision.Allowed, result.Decision);
    }

    [Fact]
    public void Verification_failure_is_rejected()
    {
        var result = _evaluator.Evaluate(
            new ReplacementPolicy { ReplaceOriginal = true },
            Context(100, 50, outputVerified: false));

        Assert.Equal(ReplacementDecision.RejectedVerificationFailure, result.Decision);
    }

    [Fact]
    public void Cancellation_is_rejected()
    {
        var result = _evaluator.Evaluate(
            new ReplacementPolicy { ReplaceOriginal = true },
            Context(100, 50, isCancellationRequested: true));

        Assert.Equal(ReplacementDecision.RejectedCancelled, result.Decision);
    }

    [Fact]
    public void Reduction_precision_is_rounded_to_two_decimals()
    {
        var result = _evaluator.Evaluate(new ReplacementPolicy { ReplaceOriginal = true }, Context(3, 2));

        Assert.Equal(33.33, result.ReductionPercentage);
    }

    private static ReplacementEvaluationContext Context(
        long? sourceSize,
        long? outputSize,
        bool outputVerified = true,
        bool isRawSource = false,
        bool isAnimatedSource = false,
        bool wouldLoseTransparency = false,
        bool isCancellationRequested = false) => new()
    {
        SourceFormat = ImageFormat.Jpeg,
        SourceSizeBytes = sourceSize,
        OutputSizeBytes = outputSize,
        OutputVerified = outputVerified,
        IsRawSource = isRawSource,
        IsAnimatedSource = isAnimatedSource,
        WouldLoseTransparency = wouldLoseTransparency,
        IsCancellationRequested = isCancellationRequested
    };
}
