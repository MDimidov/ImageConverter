using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class WatermarkSettings
{
    public bool Enabled { get; init; }
    public WatermarkType Type { get; init; }
    public string Text { get; init; } = string.Empty;
    public string FontFamily { get; init; } = "Arial";
    public double FontSize { get; init; } = 32;
    public double Opacity { get; init; } = .5;
    public WatermarkPosition Position { get; init; } = WatermarkPosition.BottomRight;
    public int MarginX { get; init; } = 16;
    public int MarginY { get; init; } = 16;
    public double RotationAngle { get; init; }
    public double ImageScalePercentage { get; init; } = 20;
    public bool Shadow { get; init; }
    public bool Outline { get; init; }
    public double CustomX { get; init; } = .5;
    public double CustomY { get; init; } = .5;
    public string? ImagePath { get; init; }
}
