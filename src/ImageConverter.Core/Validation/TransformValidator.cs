using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Validation;

public static class TransformValidator
{
    public static (bool IsValid, Phase8ErrorCode ErrorCode, string? Message) Validate(TransformSettings settings, ImageDimensions oriented)
    {
        if (oriented.Width <= 0 || oriented.Height <= 0 || settings.MinimumOutputDimension <= 0)
            return (false, Phase8ErrorCode.InvalidCrop, "Image dimensions are invalid.");
        if (settings.CropMode == CropMode.None) return (true, Phase8ErrorCode.None, null);
        var c = settings.Crop;
        if (!new[] { c.X, c.Y, c.Width, c.Height }.All(double.IsFinite) || c.X < 0 || c.Y < 0 || c.Width <= 0 || c.Height <= 0)
            return (false, Phase8ErrorCode.InvalidCrop, "Crop coordinates must be finite and positive.");
        if (c.X + c.Width > 1 || c.Y + c.Height > 1)
            return (false, Phase8ErrorCode.CropOutsideBounds, "Crop rectangle is outside image bounds.");
        if (Math.Floor(c.Width * oriented.Width) < settings.MinimumOutputDimension || Math.Floor(c.Height * oriented.Height) < settings.MinimumOutputDimension)
            return (false, Phase8ErrorCode.InvalidCrop, "Crop result is smaller than the minimum output dimensions.");
        return (true, Phase8ErrorCode.None, null);
    }

    public static TransformPlan Plan(TransformSettings settings, ImageDimensions oriented)
    {
        var rotated = settings.Rotation is RotationMode.Clockwise90 or RotationMode.Clockwise270
            ? new ImageDimensions(oriented.Height, oriented.Width) : oriented;
        var validation = Validate(settings, rotated);
        if (!validation.IsValid) throw new ArgumentOutOfRangeException(nameof(settings), validation.Message);
        if (settings.CropMode == CropMode.None) return new(settings.Rotation, settings.Flip, null, oriented, rotated);
        var c = settings.Crop;
        return new(settings.Rotation, settings.Flip, c, oriented,
            new ImageDimensions(Math.Max(1, (int)Math.Floor(c.Width * rotated.Width)), Math.Max(1, (int)Math.Floor(c.Height * rotated.Height))));
    }

    public static IReadOnlyList<string> ProcessingOrder { get; } = ["Decode", "NormalizeOrientation", "RawOrSvg", "RotateAndFlip", "Crop", "Resize", "Watermark", "Encode", "Verify"];
}
