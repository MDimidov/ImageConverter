using ImageConverter.Core.Conversion;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Tests;

public sealed class AnimationPolicyEvaluatorTests
{
    [Fact] public void Static_file_has_no_loss_warning() { var r = AnimationPolicyEvaluator.Evaluate(false, 1, AnimationPolicy.FirstFrameOnly, false); Assert.True(r.IsAllowed); Assert.False(r.AnimationLost); Assert.Null(r.Warning); }
    [Fact] public void Keep_requires_encoder() { var r = AnimationPolicyEvaluator.Evaluate(true, 3, AnimationPolicy.KeepAnimation, false); Assert.False(r.IsAllowed); Assert.Equal("unsupported_animation_preserving_conversion", r.RejectionCode); }
    [Fact] public void First_frame_warns() { var r = AnimationPolicyEvaluator.Evaluate(true, 12, AnimationPolicy.FirstFrameOnly, false); Assert.True(r.AnimationLost); Assert.Equal(AnimationWarningCode.AnimationDiscarded, r.WarningCode); Assert.Contains("12 frames", r.Warning); }
    [Fact] public void Export_requires_sequence() => Assert.True(AnimationPolicyEvaluator.Evaluate(true, 2, AnimationPolicy.ExportFrames, false).FrameExportRequired);
    [Fact] public void Reject_only_rejects_animation() { Assert.False(AnimationPolicyEvaluator.Evaluate(true, 2, AnimationPolicy.Reject, false).IsAllowed); Assert.True(AnimationPolicyEvaluator.Evaluate(false, 1, AnimationPolicy.Reject, false).IsAllowed); }
    [Theory] [InlineData(3, "photo_frame_0001.png")] [InlineData(10000, "photo_frame_00001.png")]
    public void Frame_names_are_deterministic(int count, string expected) => Assert.Equal(expected, FramePathGenerator.CreateFrameFileName("photo.gif", 1, count, ImageFormat.Png));
    [Fact] public void Bad_limits_use_defaults() { var r = new AnimationLimits { MaximumFrameCount = -1, MaximumTotalFramePixels = 0 }.Sanitize(); Assert.Equal(1000, r.MaximumFrameCount); Assert.Equal(500_000_000, r.MaximumTotalFramePixels); }
}
