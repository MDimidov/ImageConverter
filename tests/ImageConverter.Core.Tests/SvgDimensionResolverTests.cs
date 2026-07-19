using ImageConverter.Core.Conversion;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Tests;

public sealed class SvgDimensionResolverTests
{
    [Fact]
    public void Uses_explicit_width_and_height()
    {
        var result = Resolve(new SvgDocumentDimensions(100, 50, null, null), new SvgRasterizationSettings { Width = 20, Height = 10 });

        Assert.Equal(20, result.Width);
        Assert.Equal(10, result.Height);
    }

    [Fact]
    public void Width_only_preserves_aspect_ratio()
    {
        var result = Resolve(new SvgDocumentDimensions(100, 50, null, null), new SvgRasterizationSettings { Width = 200 });

        Assert.Equal(200, result.Width);
        Assert.Equal(100, result.Height);
    }

    [Fact]
    public void Height_only_preserves_viewbox_aspect_ratio()
    {
        var result = Resolve(new SvgDocumentDimensions(null, null, 400, 100), new SvgRasterizationSettings { Height = 50 });

        Assert.Equal(200, result.Width);
        Assert.Equal(50, result.Height);
    }

    [Fact]
    public void Missing_dimensions_use_fallback_canvas()
    {
        var result = Resolve(new SvgDocumentDimensions(null, null, null, null), new SvgRasterizationSettings());

        Assert.Equal(1920, result.Width);
        Assert.Equal(1080, result.Height);
        Assert.True(result.UsedFallbackCanvas);
    }

    [Fact]
    public void Scale_and_dpi_are_applied()
    {
        var result = Resolve(new SvgDocumentDimensions(100, 50, null, null), new SvgRasterizationSettings { Scale = 2, Dpi = 192 });

        Assert.Equal(400, result.Width);
        Assert.Equal(200, result.Height);
    }

    [Fact]
    public void Safety_limits_are_enforced()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Resolve(
            new SvgDocumentDimensions(200, 200, null, null),
            new SvgRasterizationSettings(),
            new SvgSecurityPolicy { MaximumWidth = 100 }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejects_invalid_requested_width(int width)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Resolve(
            new SvgDocumentDimensions(100, 100, null, null),
            new SvgRasterizationSettings { Width = width }));
    }

    private static SvgDimensionResult Resolve(
        SvgDocumentDimensions document,
        SvgRasterizationSettings settings,
        SvgSecurityPolicy? policy = null) =>
        SvgDimensionResolver.Resolve(document, settings, policy ?? SvgSecurityPolicy.SafeDefault);
}
