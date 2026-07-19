namespace ImageConverter.Core.Models;

public sealed class SvgRasterizationSettings
{
    public int? Width { get; init; }
    public int? Height { get; init; }
    public double Scale { get; init; } = 1.0;
    public double Dpi { get; init; } = 96.0;
    public string BackgroundColor { get; init; } = "#FFFFFF";
    public bool PreserveTransparency { get; init; } = true;
}
