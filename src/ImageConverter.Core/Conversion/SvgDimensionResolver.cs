using ImageConverter.Core.Models;

namespace ImageConverter.Core.Conversion;

public static class SvgDimensionResolver
{
    public const int FallbackWidth = 1920;
    public const int FallbackHeight = 1080;
    public const string FallbackWarning = "SVG does not declare usable dimensions. A 1920 x 1080 fallback canvas was used.";

    public static SvgDimensionResult Resolve(
        SvgDocumentDimensions document,
        SvgRasterizationSettings settings,
        SvgSecurityPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(policy);

        policy = policy.Sanitize();
        if (!IsPositive(settings.Scale) || !IsPositive(settings.Dpi))
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "SVG scale and DPI must be positive finite numbers.");
        }

        var warnings = new List<string>();
        var requestedWidth = ValidateOptional(settings.Width, nameof(settings.Width));
        var requestedHeight = ValidateOptional(settings.Height, nameof(settings.Height));
        var usedFallback = false;
        var baseWidth = requestedWidth;
        var baseHeight = requestedHeight;

        var intrinsicWidth = PositiveOrNull(document.IntrinsicWidth);
        var intrinsicHeight = PositiveOrNull(document.IntrinsicHeight);
        var viewBoxWidth = PositiveOrNull(document.ViewBoxWidth);
        var viewBoxHeight = PositiveOrNull(document.ViewBoxHeight);
        var aspect = ResolveAspect(intrinsicWidth, intrinsicHeight, viewBoxWidth, viewBoxHeight);

        if (baseWidth is not null && baseHeight is null)
        {
            baseHeight = aspect is null ? FallbackHeight : baseWidth.Value / aspect.Value;
        }
        else if (baseHeight is not null && baseWidth is null)
        {
            baseWidth = aspect is null ? FallbackWidth : baseHeight.Value * aspect.Value;
        }
        else if (baseWidth is null && baseHeight is null)
        {
            if (intrinsicWidth is not null && intrinsicHeight is not null)
            {
                baseWidth = intrinsicWidth;
                baseHeight = intrinsicHeight;
            }
            else if (viewBoxWidth is not null && viewBoxHeight is not null)
            {
                baseWidth = viewBoxWidth;
                baseHeight = viewBoxHeight;
            }
            else
            {
                baseWidth = FallbackWidth;
                baseHeight = FallbackHeight;
                usedFallback = true;
                warnings.Add(FallbackWarning);
            }
        }

        var multiplier = settings.Scale * (settings.Dpi / 96.0);
        var width = checked((long)Math.Round(baseWidth!.Value * multiplier, MidpointRounding.AwayFromZero));
        var height = checked((long)Math.Round(baseHeight!.Value * multiplier, MidpointRounding.AwayFromZero));
        ValidateFinal(width, height, policy);

        return new SvgDimensionResult((int)width, (int)height, usedFallback, warnings);
    }

    private static double? ResolveAspect(double? intrinsicWidth, double? intrinsicHeight, double? viewBoxWidth, double? viewBoxHeight)
    {
        if (intrinsicWidth is not null && intrinsicHeight is not null)
        {
            return intrinsicWidth.Value / intrinsicHeight.Value;
        }

        return viewBoxWidth is not null && viewBoxHeight is not null ? viewBoxWidth.Value / viewBoxHeight.Value : null;
    }

    private static double? ValidateOptional(int? value, string name)
    {
        if (value is null)
        {
            return null;
        }

        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(name, "SVG raster dimensions must be positive.");
        }

        return value.Value;
    }

    private static double? PositiveOrNull(double? value) => IsPositive(value) ? value : null;

    private static bool IsPositive(double? value) => value is > 0 && double.IsFinite(value.Value);

    private static void ValidateFinal(long width, long height, SvgSecurityPolicy policy)
    {
        if (width <= 0 || height <= 0 || width > int.MaxValue || height > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Resolved SVG dimensions are invalid.");
        }

        if (width > policy.MaximumWidth)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Resolved SVG width exceeds the safety limit.");
        }

        if (height > policy.MaximumHeight)
        {
            throw new ArgumentOutOfRangeException(nameof(height), "Resolved SVG height exceeds the safety limit.");
        }

        var megapixels = width * height / 1_000_000d;
        if (megapixels > policy.MaximumMegapixels)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Resolved SVG dimensions exceed the megapixel safety limit.");
        }
    }
}
