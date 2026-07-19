using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class AppSettings
{
    public GeneralSettings General { get; init; } = new();

    public ConversionDefaults Conversion { get; init; } = new();

    public FileSettings Files { get; init; } = new();

    public SafetySettings Safety { get; init; } = new();

    public SvgSettings Svg { get; init; } = new();

    public AnimationSettings Animation { get; init; } = new();

    public RawSettings Raw { get; init; } = new();

    public OptimizationSettings Optimization { get; init; } = new();

    public HistoryOptions History { get; init; } = new();

    public static AppSettings Default => new();
}

public sealed class OptimizationSettings
{
    public OptimizationMode Mode { get; init; } = OptimizationMode.FixedQuality;
    public decimal TargetValue { get; init; } = 500;
    public FileSizeUnit Unit { get; init; } = FileSizeUnit.KB;
    public TargetSizePolicy Policy { get; init; } = TargetSizePolicy.BestEffort;
    public int MinimumQuality { get; init; } = 35;
    public int MaximumQuality { get; init; } = 95;
    public int MaximumAttempts { get; init; } = 10;
    public bool AllowDimensionReduction { get; init; }
    public int MinimumLongEdgePixels { get; init; } = 640;
    public double DimensionReductionStep { get; init; } = .90;
    public int MaximumDimensionStages { get; init; } = 5;
    public int MaximumTotalAttempts { get; init; } = 50;
    public int MaximumConcurrentJobs { get; init; } = 1;
    public int TimeoutSeconds { get; init; } = 120;
}

public sealed class RawSettings
{
    public RawProcessingMode DefaultMode { get; init; } = RawProcessingMode.EmbeddedPreview;
    public bool AllowPreviewFallback { get; init; }
    public RawWhiteBalanceMode WhiteBalanceMode { get; init; } = RawWhiteBalanceMode.Camera;
    public double ExposureCompensationEv { get; init; }
    public bool AutoBright { get; init; } = true;
    public bool HighlightRecovery { get; init; } = true;
    public bool NoiseReduction { get; init; }
    public RawDemosaicQuality DemosaicQuality { get; init; } = RawDemosaicQuality.Balanced;
    public string OutputColorSpace { get; init; } = "sRGB";
    public long MaximumInputBytes { get; init; } = 1_073_741_824;
    public int MaximumWidth { get; init; } = 30_000;
    public int MaximumHeight { get; init; } = 30_000;
    public double MaximumMegapixels { get; init; } = 200;
    public int MaximumConcurrentFullDevelopmentJobs { get; init; } = 1;
    public int ExternalProcessTimeoutSeconds { get; init; } = 180;

    public RawDevelopmentSettings ToDevelopmentSettings() => new RawDevelopmentSettings
    {
        Mode = DefaultMode, AllowPreviewFallback = AllowPreviewFallback, WhiteBalanceMode = WhiteBalanceMode,
        ExposureCompensationEv = ExposureCompensationEv, AutoBright = AutoBright,
        HighlightRecovery = HighlightRecovery, NoiseReduction = NoiseReduction,
        DemosaicQuality = DemosaicQuality, OutputColorSpace = OutputColorSpace
    }.Sanitize();

    public RawLimits ToLimits() => new RawLimits
    {
        MaximumInputBytes = MaximumInputBytes, MaximumWidth = MaximumWidth, MaximumHeight = MaximumHeight,
        MaximumMegapixels = MaximumMegapixels, MaximumConcurrentFullDevelopmentJobs = MaximumConcurrentFullDevelopmentJobs,
        ExternalProcessTimeoutSeconds = ExternalProcessTimeoutSeconds
    }.Sanitize();
}

public sealed class AnimationSettings
{
    public AnimationPolicy DefaultPolicy { get; init; } = AnimationPolicy.KeepAnimation;
    public ImageFormat DefaultFrameExportFormat { get; init; } = ImageFormat.WebP;
    public int MaximumFrameCount { get; init; } = 1000;
    public long MaximumTotalFramePixels { get; init; } = 500_000_000;
}

public sealed class SvgSettings
{
    public int? DefaultWidth { get; init; }
    public int? DefaultHeight { get; init; }
    public double DefaultScale { get; init; } = 1.0;
    public double DefaultDpi { get; init; } = 96.0;
    public int FallbackWidth { get; init; } = 1920;
    public int FallbackHeight { get; init; } = 1080;
    public int MaximumWidth { get; init; } = 16_384;
    public int MaximumHeight { get; init; } = 16_384;
    public double MaximumMegapixels { get; init; } = 100;
    public long MaximumInputBytes { get; init; } = 10_485_760;
    public bool PreserveTransparency { get; init; } = true;
    public string BackgroundColor { get; init; } = "#FFFFFF";
    public bool AllowExternalResources { get; init; }
    public bool AllowScripts { get; init; }
    public bool AllowExternalEntities { get; init; }

    public SvgRasterizationSettings ToRasterizationSettings() => new()
    {
        Width = DefaultWidth is > 0 ? DefaultWidth : null,
        Height = DefaultHeight is > 0 ? DefaultHeight : null,
        Scale = double.IsFinite(DefaultScale) && DefaultScale > 0 ? DefaultScale : 1.0,
        Dpi = double.IsFinite(DefaultDpi) && DefaultDpi > 0 ? DefaultDpi : 96.0,
        PreserveTransparency = PreserveTransparency,
        BackgroundColor = string.IsNullOrWhiteSpace(BackgroundColor) ? "#FFFFFF" : BackgroundColor
    };

    public SvgSecurityPolicy ToSecurityPolicy() => new SvgSecurityPolicy
    {
        MaximumInputBytes = MaximumInputBytes,
        MaximumWidth = MaximumWidth,
        MaximumHeight = MaximumHeight,
        MaximumMegapixels = MaximumMegapixels,
        AllowExternalResources = false,
        AllowScripts = false,
        AllowExternalEntities = false
    }.Sanitize();
}

public sealed class GeneralSettings
{
    public string Theme { get; init; } = "System";

    public int MaxConcurrentJobs { get; init; } = 4;

    public bool RememberLastSettings { get; init; } = true;
}

public sealed class ConversionDefaults
{
    public string DefaultPreset { get; init; } = "Small File";

    public OutputMode DefaultOutputMode { get; init; } = OutputMode.OneFormatForAll;

    public ImageFormat DefaultOutputFormat { get; init; } = ImageFormat.WebP;

    public bool RecursiveFolderScanning { get; init; }
}

public sealed class FileSettings
{
    public string DefaultOutputLocation { get; init; } = "Subfolder";

    public string DefaultSubfolderName { get; init; } = "Converted";

    public string NameConflictBehavior { get; init; } = "AutoRename";
}

public sealed class SafetySettings
{
    public bool ReplaceOriginals { get; init; }

    public bool ReplaceOnlyIfSmaller { get; init; } = true;

    public double MinimumReductionPercentage { get; init; }

    public bool CreateBackup { get; init; } = true;

    public BackupMode BackupMode { get; init; } = BackupMode.SiblingFolder;

    public string BackupFolderName { get; init; } = "Backup";

    public string? CustomBackupFolder { get; init; }

    public bool PreserveTimestamps { get; init; } = true;

    public bool AllowTransparencyLoss { get; init; }

    public bool AllowAnimationLoss { get; init; }

    public ReplacementPolicy ToReplacementPolicy() => new()
    {
        ReplaceOriginal = ReplaceOriginals,
        ReplaceOnlyIfSmaller = ReplaceOnlyIfSmaller,
        MinimumReductionPercentage = MinimumReductionPercentage,
        CreateBackup = CreateBackup,
        BackupMode = BackupMode,
        BackupFolderName = string.IsNullOrWhiteSpace(BackupFolderName) ? "Backup" : BackupFolderName,
        CustomBackupFolder = CustomBackupFolder,
        PreserveTimestamps = PreserveTimestamps,
        AllowTransparencyLoss = AllowTransparencyLoss,
        AllowAnimationLoss = AllowAnimationLoss
    };
}
