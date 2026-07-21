using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Validation;

public static class WatermarkValidator
{
    public const int MaximumTextLength = 500;
    public static (bool IsValid, Phase8ErrorCode ErrorCode, string? Message) Validate(WatermarkSettings settings)
    {
        if (!settings.Enabled) return (true, Phase8ErrorCode.None, null);
        if (!double.IsFinite(settings.Opacity) || settings.Opacity is < 0 or > 1 || !double.IsFinite(settings.RotationAngle))
            return Invalid("Watermark opacity or rotation is invalid.");
        if (settings.MarginX < 0 || settings.MarginY < 0) return Invalid("Watermark margins cannot be negative.");
        if (settings.Type == WatermarkType.Text && (string.IsNullOrWhiteSpace(settings.Text) || settings.Text.Length > MaximumTextLength || !double.IsFinite(settings.FontSize) || settings.FontSize <= 0))
            return Invalid("Text watermark requires bounded non-empty text and a positive font size.");
        if (settings.Type == WatermarkType.Image && string.IsNullOrWhiteSpace(settings.ImagePath))
            return (false, Phase8ErrorCode.WatermarkFileMissing, "Image watermark file is required.");
        if (settings.ImagePath is not null && (settings.ImagePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || settings.ImagePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || settings.ImagePath.StartsWith("file://", StringComparison.OrdinalIgnoreCase)))
            return Invalid("Remote and URI watermark references are not allowed.");
        if (!double.IsFinite(settings.ImageScalePercentage) || settings.ImageScalePercentage is <= 0 or > 100) return Invalid("Image watermark scale must be between 0 and 100 percent.");
        return (true, Phase8ErrorCode.None, null);
    }
    private static (bool, Phase8ErrorCode, string) Invalid(string message) => (false, Phase8ErrorCode.InvalidWatermark, message);
}
