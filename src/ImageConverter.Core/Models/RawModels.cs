using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class RawImageInfo
{
    public bool IsRaw { get; init; }
    public ImageFormat RawFormat { get; init; }
    public string? CameraMake { get; init; }
    public string? CameraModel { get; init; }
    public int? FullWidth { get; init; }
    public int? FullHeight { get; init; }
    public int? PreviewWidth { get; init; }
    public int? PreviewHeight { get; init; }
    public bool HasEmbeddedPreview { get; init; }
    public bool SupportsFullDevelopment { get; init; }
    public int? BitDepth { get; init; }
    public string? ColorFilterArray { get; init; }
    public string? LensModel { get; init; }
}

public sealed class RawDevelopmentSettings
{
    public RawProcessingMode Mode { get; init; } = RawProcessingMode.EmbeddedPreview;
    public bool AllowPreviewFallback { get; init; }
    public RawWhiteBalanceMode WhiteBalanceMode { get; init; } = RawWhiteBalanceMode.Camera;
    public double ExposureCompensationEv { get; init; }
    public bool AutoBright { get; init; } = true;
    public bool HighlightRecovery { get; init; } = true;
    public bool NoiseReduction { get; init; }
    public RawDemosaicQuality DemosaicQuality { get; init; } = RawDemosaicQuality.Balanced;
    public bool ApplyCameraOrientation { get; init; } = true;
    public string OutputColorSpace { get; init; } = "sRGB";

    public RawDevelopmentSettings Sanitize() => new()
    {
        Mode = Enum.IsDefined(Mode) ? Mode : RawProcessingMode.EmbeddedPreview,
        AllowPreviewFallback = AllowPreviewFallback,
        WhiteBalanceMode = Enum.IsDefined(WhiteBalanceMode) ? WhiteBalanceMode : RawWhiteBalanceMode.Camera,
        ExposureCompensationEv = double.IsFinite(ExposureCompensationEv) ? Math.Clamp(ExposureCompensationEv, -3, 3) : 0,
        AutoBright = AutoBright, HighlightRecovery = HighlightRecovery, NoiseReduction = NoiseReduction,
        DemosaicQuality = Enum.IsDefined(DemosaicQuality) ? DemosaicQuality : RawDemosaicQuality.Balanced,
        ApplyCameraOrientation = ApplyCameraOrientation, OutputColorSpace = "sRGB"
    };
}

public sealed class RawLimits
{
    public long MaximumInputBytes { get; init; } = 1_073_741_824;
    public int MaximumWidth { get; init; } = 30_000;
    public int MaximumHeight { get; init; } = 30_000;
    public double MaximumMegapixels { get; init; } = 200;
    public int MaximumConcurrentFullDevelopmentJobs { get; init; } = 1;
    public int ExternalProcessTimeoutSeconds { get; init; } = 180;
    public int MaximumCapturedOutputBytes { get; init; } = 65_536;

    public RawLimits Sanitize() => new()
    {
        MaximumInputBytes = MaximumInputBytes is > 0 and <= 4_294_967_296 ? MaximumInputBytes : 1_073_741_824,
        MaximumWidth = MaximumWidth is > 0 and <= 100_000 ? MaximumWidth : 30_000,
        MaximumHeight = MaximumHeight is > 0 and <= 100_000 ? MaximumHeight : 30_000,
        MaximumMegapixels = double.IsFinite(MaximumMegapixels) && MaximumMegapixels is > 0 and <= 1000 ? MaximumMegapixels : 200,
        MaximumConcurrentFullDevelopmentJobs = MaximumConcurrentFullDevelopmentJobs is >= 1 and <= 2 ? MaximumConcurrentFullDevelopmentJobs : 1,
        ExternalProcessTimeoutSeconds = ExternalProcessTimeoutSeconds is >= 10 and <= 1800 ? ExternalProcessTimeoutSeconds : 180,
        MaximumCapturedOutputBytes = MaximumCapturedOutputBytes is >= 4096 and <= 1_048_576 ? MaximumCapturedOutputBytes : 65_536
    };

    public RawFailureCode Validate(long bytes, int? width, int? height)
    {
        var safe = Sanitize();
        if (bytes > safe.MaximumInputBytes) return RawFailureCode.FileSizeExceedsLimit;
        if (width is > 0 && height is > 0 && (width > safe.MaximumWidth || height > safe.MaximumHeight || width * (long)height / 1_000_000d > safe.MaximumMegapixels))
            return RawFailureCode.DimensionsExceedLimit;
        return RawFailureCode.None;
    }
}

public sealed class RawFormatCapability
{
    public ImageFormat Format { get; init; }
    public RawCapabilityState Inspection { get; init; }
    public RawCapabilityState PreviewExtraction { get; init; }
    public RawCapabilityState FullDevelopment { get; init; }
}

public sealed class RawCapabilities
{
    public string BackendName { get; init; } = "Unavailable";
    public string BackendVersion { get; init; } = "Unknown";
    public string? BackendPath { get; init; }
    public string? FailureReason { get; init; }
    public IReadOnlyList<RawFormatCapability> Formats { get; init; } = [];
    public RawFormatCapability For(ImageFormat format) => Formats.FirstOrDefault(x => x.Format == format) ?? new RawFormatCapability { Format = format };
}

public sealed class RawProcessingResult
{
    public bool Success { get; init; }
    public RawProcessingMode RequestedMode { get; init; }
    public RawProcessingMode ActualMode { get; init; }
    public bool FallbackOccurred { get; init; }
    public int? Width { get; init; }
    public int? Height { get; init; }
    public RawFailureCode FailureCode { get; init; }
    public string? ErrorMessage { get; init; }
    public string BackendName { get; init; } = "Unavailable";
    public string BackendVersion { get; init; } = "Unknown";
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
