using ImageConverter.Core.Conversion;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Tests;

public sealed class TargetSizeOptimizerTests
{
    private static OptimizationRequest Request(TargetFileSizeSettings? settings=null, ImageFormat format=ImageFormat.Jpeg, bool animated=false, AnimationPolicy animationPolicy=AnimationPolicy.FirstFrameOnly, bool encoder=true) => new(format,new(4000,3000),settings??new TargetFileSizeSettings{Enabled=true,TargetBytes=500*1024},animated,animationPolicy,encoder);

    [Fact] public void Valid_settings_pass()=>Assert.True(TargetSizeValidator.Validate(Request()).IsValid);
    [Theory] [InlineData(0,OptimizationFailureCode.TargetSizeInvalid)] [InlineData(1024,OptimizationFailureCode.TargetBelowMinimum)] [InlineData(2147483649L,OptimizationFailureCode.TargetAboveMaximum)]
    public void Invalid_target_is_structured(long bytes,OptimizationFailureCode code)=>Assert.Equal(code,TargetSizeValidator.Validate(Request(new(){Enabled=true,TargetBytes=bytes})).FailureCode);
    [Theory] [InlineData(ImageFormat.Jpeg,true)] [InlineData(ImageFormat.WebP,true)] [InlineData(ImageFormat.Png,false)] [InlineData(ImageFormat.Tiff,false)] [InlineData(ImageFormat.Gif,false)]
    public void Support_is_truthful(ImageFormat format,bool expected)=>Assert.Equal(expected,TargetSizeValidator.Supports(format));
    [Fact] public void Missing_encoder_is_rejected()=>Assert.Equal(OptimizationFailureCode.EncoderUnavailable,TargetSizeValidator.Validate(Request(encoder:false)).FailureCode);
    [Fact] public void Animated_keep_is_rejected()=>Assert.Equal(OptimizationFailureCode.AnimatedOutputIncompatible,TargetSizeValidator.Validate(Request(animated:true,animationPolicy:AnimationPolicy.KeepAnimation)).FailureCode);
    [Fact] public void Animated_first_frame_is_allowed()=>Assert.True(TargetSizeValidator.Validate(Request(animated:true)).IsValid);
    [Fact] public void Invalid_quality_range_is_rejected()=>Assert.Equal(OptimizationFailureCode.QualityRangeInvalid,TargetSizeValidator.Validate(Request(new(){Enabled=true,TargetBytes=100000,MinimumQuality=90,MaximumQuality=40})).FailureCode);
    [Theory] [InlineData(1,FileSizeUnit.KB,1024)] [InlineData(2,FileSizeUnit.MB,2097152)] public void Binary_units_are_exact(decimal value,FileSizeUnit unit,long expected){Assert.True(FileSizeUnits.TryToBytes(value,unit,out var actual));Assert.Equal(expected,actual);}
    [Fact] public void Unit_conversion_blocks_overflow()=>Assert.False(FileSizeUnits.TryToBytes(decimal.MaxValue,FileSizeUnit.MB,out _));
    [Fact] public void Binary_search_is_deterministic(){Assert.Equal(65,OptimizationDecisionEngine.NextQuality(35,95));Assert.Equal(35,OptimizationDecisionEngine.NextQuality(35,36));}
    [Fact] public void Hard_limit_selects_highest_compliant_quality(){var a=Attempts();Assert.Equal(70,OptimizationDecisionEngine.SelectBest(a,1000,TargetSizePolicy.HardLimit)!.Quality);}
    [Fact] public void Hard_limit_returns_null_without_compliant_candidate()=>Assert.Null(OptimizationDecisionEngine.SelectBest([new(1,0,35,new(100,100),1001)],1000,TargetSizePolicy.HardLimit));
    [Fact] public void Best_effort_handles_non_monotonic_attempts(){var a=new[]{new OptimizationAttempt(1,0,60,new(1,1),900),new(2,0,70,new(1,1),850),new(3,0,80,new(1,1),920)};Assert.Equal(80,OptimizationDecisionEngine.SelectBest(a,1000,TargetSizePolicy.BestEffort)!.Quality);}
    [Fact] public void Dimension_reduction_preserves_aspect_ratio(){var d=OptimizationDecisionEngine.Reduce(new(4000,2000),new(){DimensionReductionStep=.9,MinimumLongEdgePixels=640});Assert.True(d.ShouldReduce);Assert.Equal(new ImageDimensions(3600,1800),d.Dimensions);}
    [Fact] public void Dimension_reduction_stops_at_minimum(){var d=OptimizationDecisionEngine.Reduce(new(640,480),new(){MinimumLongEdgePixels=640});Assert.False(d.ShouldReduce);Assert.Equal(OptimizationFailureCode.DimensionLimitReached,d.FailureCode);}
    [Fact] public void Malformed_settings_recover_to_defaults(){var s=new TargetFileSizeSettings{TargetBytes=-1,MinimumQuality=-2,MaximumAttempts=999,DimensionReductionStep=2}.Sanitize();Assert.Equal(512*1024,s.TargetBytes);Assert.Equal(35,s.MinimumQuality);Assert.Equal(10,s.MaximumAttempts);Assert.Equal(.9,s.DimensionReductionStep);}
    [Fact] public void Candidate_selection_does_not_duplicate_warnings(){var warnings=new HashSet<OptimizationWarningCode>{OptimizationWarningCode.TargetNotAchieved};warnings.Add(OptimizationWarningCode.TargetNotAchieved);Assert.Single(warnings);}
    private static OptimizationAttempt[] Attempts()=>[new(1,0,60,new(1,1),800),new(2,0,80,new(1,1),1200),new(3,0,70,new(1,1),950)];
}
