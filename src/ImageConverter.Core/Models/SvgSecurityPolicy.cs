namespace ImageConverter.Core.Models;

public sealed class SvgSecurityPolicy
{
    public long MaximumInputBytes { get; init; } = 10_485_760;
    public int MaximumWidth { get; init; } = 16_384;
    public int MaximumHeight { get; init; } = 16_384;
    public double MaximumMegapixels { get; init; } = 100;
    public bool AllowExternalResources { get; init; }
    public bool AllowScripts { get; init; }
    public bool AllowExternalEntities { get; init; }

    public static SvgSecurityPolicy SafeDefault => new();

    public SvgSecurityPolicy Sanitize() => new()
    {
        MaximumInputBytes = MaximumInputBytes is > 0 and <= 104_857_600 ? MaximumInputBytes : SafeDefault.MaximumInputBytes,
        MaximumWidth = MaximumWidth is > 0 and <= 65_536 ? MaximumWidth : SafeDefault.MaximumWidth,
        MaximumHeight = MaximumHeight is > 0 and <= 65_536 ? MaximumHeight : SafeDefault.MaximumHeight,
        MaximumMegapixels = double.IsFinite(MaximumMegapixels) && MaximumMegapixels is > 0 and <= 500 ? MaximumMegapixels : SafeDefault.MaximumMegapixels,
        AllowExternalResources = false,
        AllowScripts = false,
        AllowExternalEntities = false
    };
}
