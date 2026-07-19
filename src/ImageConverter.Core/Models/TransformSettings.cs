using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class CropRectangle
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Width { get; init; } = 1;
    public double Height { get; init; } = 1;
}

public sealed class TransformSettings
{
    public RotationMode Rotation { get; init; }
    public FlipMode Flip { get; init; }
    public CropMode CropMode { get; init; }
    public CropAspectRatio AspectRatio { get; init; } = CropAspectRatio.Original;
    public CropRectangle Crop { get; init; } = new();
    public int MinimumOutputDimension { get; init; } = 1;
}

public sealed record TransformPlan(RotationMode Rotation, FlipMode Flip, CropRectangle? Crop, ImageDimensions OrientedDimensions, ImageDimensions TransformedDimensions);
