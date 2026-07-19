using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Conversion;

public static class FileSizeUnits
{
    public const long Kilobyte = 1024;
    public const long Megabyte = 1024 * 1024;
    public static bool TryToBytes(decimal value, FileSizeUnit unit, out long bytes)
    {
        bytes = 0;
        if (value <= 0) return false;
        try { bytes = checked((long)(value * (unit == FileSizeUnit.MB ? Megabyte : Kilobyte))); return bytes > 0; }
        catch (OverflowException) { return false; }
    }
}

public static class TargetSizeValidator
{
    public const long MinimumTargetBytes = 10 * 1024;
    public const long MaximumTargetBytes = 2L * 1024 * 1024 * 1024;
    public static bool Supports(ImageFormat format, bool encoderAvailable = true) => encoderAvailable && format is ImageFormat.Jpeg or ImageFormat.WebP or ImageFormat.Heic;
    public static TargetSizeValidationResult Validate(OptimizationRequest request)
    {
        var s = request.Settings;
        if (s.TargetBytes <= 0) return Error(OptimizationFailureCode.TargetSizeInvalid, "Target size must be greater than zero.");
        if (s.TargetBytes < MinimumTargetBytes) return Error(OptimizationFailureCode.TargetBelowMinimum, "Target size must be at least 10 KB.");
        if (s.TargetBytes > MaximumTargetBytes) return Error(OptimizationFailureCode.TargetAboveMaximum, "Target size must not exceed 2 GB.");
        if (!Supports(request.OutputFormat, request.EncoderAvailable)) return Error(request.EncoderAvailable ? OptimizationFailureCode.UnsupportedOutputFormat : OptimizationFailureCode.EncoderUnavailable, "Target-size optimization is unavailable for this output format or encoder.");
        if (request.IsAnimated && request.AnimationPolicy != AnimationPolicy.FirstFrameOnly) return Error(OptimizationFailureCode.AnimatedOutputIncompatible, "Target-size optimization requires static output; select FirstFrameOnly explicitly.");
        if (s.MinimumQuality is < 1 or > 100 || s.MaximumQuality is < 1 or > 100 || s.MinimumQuality > s.MaximumQuality) return Error(OptimizationFailureCode.QualityRangeInvalid, "Quality range is invalid.");
        if (s.MaximumAttempts is < 1 or > 20 || s.MaximumTotalAttempts is < 1 or > 100 || s.MaximumDimensionStages is < 0 or > 10) return Error(OptimizationFailureCode.AttemptLimitReached, "Attempt limits are invalid.");
        if (s.MinimumLongEdgePixels < 64 || !double.IsFinite(s.DimensionReductionStep) || s.DimensionReductionStep is <= 0.5 or >= 1 || !double.IsFinite(s.AcceptableUndershootRatio) || s.AcceptableUndershootRatio is <= 0 or > 1) return Error(OptimizationFailureCode.DimensionLimitsInvalid, "Dimension reduction settings are invalid.");
        return new();
    }
    public static TargetFileSizeSettings Sanitize(TargetFileSizeSettings? s)
    {
        var d = new TargetFileSizeSettings(); if (s is null) return d;
        return new TargetFileSizeSettings { Enabled=s.Enabled, TargetBytes=s.TargetBytes is >= MinimumTargetBytes and <= MaximumTargetBytes ? s.TargetBytes : d.TargetBytes, Policy=Enum.IsDefined(s.Policy)?s.Policy:d.Policy, MinimumQuality=s.MinimumQuality is >=1 and <=100?s.MinimumQuality:d.MinimumQuality, MaximumQuality=s.MaximumQuality is >=1 and <=100?s.MaximumQuality:d.MaximumQuality, MaximumAttempts=s.MaximumAttempts is >=1 and <=20?s.MaximumAttempts:d.MaximumAttempts, AllowDimensionReduction=s.AllowDimensionReduction, MinimumLongEdgePixels=s.MinimumLongEdgePixels is >=64 and <=30000?s.MinimumLongEdgePixels:d.MinimumLongEdgePixels, DimensionReductionStep=double.IsFinite(s.DimensionReductionStep)&&s.DimensionReductionStep is >0.5 and <1?s.DimensionReductionStep:d.DimensionReductionStep, AcceptableUndershootRatio=double.IsFinite(s.AcceptableUndershootRatio)&&s.AcceptableUndershootRatio is >0 and <=1?s.AcceptableUndershootRatio:d.AcceptableUndershootRatio, MaximumDimensionStages=s.MaximumDimensionStages is >=0 and <=10?s.MaximumDimensionStages:d.MaximumDimensionStages, MaximumTotalAttempts=s.MaximumTotalAttempts is >=1 and <=100?s.MaximumTotalAttempts:d.MaximumTotalAttempts, TimeoutSeconds=s.TimeoutSeconds is >=5 and <=600?s.TimeoutSeconds:d.TimeoutSeconds };
    }
    private static TargetSizeValidationResult Error(OptimizationFailureCode code,string message)=>new(){FailureCode=code,Message=message};
}

public static class OptimizationDecisionEngine
{
    public static int NextQuality(int low, int high) => low + (high - low) / 2;
    public static OptimizationAttempt? SelectBest(IEnumerable<OptimizationAttempt> attempts, long target, TargetSizePolicy policy)
    {
        var list=attempts.ToList(); if(list.Count==0)return null;
        var compliant=list.Where(a=>a.Bytes<=target).OrderByDescending(a=>a.Quality).ThenByDescending(a=>a.Bytes).ThenBy(a=>a.Number).FirstOrDefault();
        if(policy==TargetSizePolicy.HardLimit)return compliant;
        return compliant ?? list.OrderBy(a=>Math.Abs((decimal)a.Bytes-target)).ThenByDescending(a=>a.Quality).ThenBy(a=>a.Number).First();
    }
    public static DimensionReductionDecision Reduce(ImageDimensions current, TargetFileSizeSettings settings)
    {
        var edge=Math.Max(current.Width,current.Height); if(edge<=settings.MinimumLongEdgePixels)return new(false,current,OptimizationFailureCode.DimensionLimitReached);
        var next=Math.Max(settings.MinimumLongEdgePixels,(int)Math.Floor(edge*settings.DimensionReductionStep));
        var scale=next/(double)edge; return new(true,new(Math.Max(1,(int)Math.Round(current.Width*scale)),Math.Max(1,(int)Math.Round(current.Height*scale))));
    }
}
