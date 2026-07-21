using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ConversionSettings
{
    public OutputMode OutputMode { get; set; } = OutputMode.OneFormatForAll;

    public ImageFormat OutputFormat { get; set; } = ImageFormat.Jpeg;

    public string PresetName { get; set; } = "balanced";

    public int Quality { get; set; } = 85;

    public MetadataPolicy MetadataPolicy { get; set; } = MetadataPolicy.PreserveEssential;

    public ResizeSettings Resize { get; set; } = ResizeSettings.None;

    public SvgRasterizationSettings SvgRasterization { get; set; } = new();

    public ReplacementPolicy ReplacementPolicy { get; set; } = new();

    public AnimationPolicy AnimationPolicy { get; set; } = AnimationPolicy.Reject;

    public ImageFormat FrameExportFormat { get; set; } = ImageFormat.Jpeg;

    public AnimationLimits AnimationLimits { get; set; } = new();

    public RawDevelopmentSettings RawDevelopment { get; set; } = new();

    public RawLimits RawLimits { get; set; } = new();

    public OptimizationMode OptimizationMode { get; set; } = OptimizationMode.FixedQuality;

    public TargetFileSizeSettings TargetFileSize { get; set; } = new();

    public TransformSettings Transform { get; set; } = new();

    public WatermarkSettings Watermark { get; set; } = new();

    public BatchRenameSettings BatchRename { get; set; } = new();
}
