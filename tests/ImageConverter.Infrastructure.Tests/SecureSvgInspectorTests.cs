using ImageConverter.Core.Models;
using ImageConverter.Infrastructure.Imaging;

namespace ImageConverter.Infrastructure.Tests;

public sealed class SecureSvgInspectorTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), "ImageConverter.Svg.Tests", Guid.NewGuid().ToString("N"));
    private readonly SecureSvgInspector _inspector = new();

    public SecureSvgInspectorTests()
    {
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public void Reads_intrinsic_dimensions_and_viewbox()
    {
        var path = CreateSvg("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"100\" height=\"50\" viewBox=\"0 0 200 100\"/>");

        var result = _inspector.Inspect(path, SvgSecurityPolicy.SafeDefault, CancellationToken.None);

        Assert.Equal(100, result.IntrinsicWidth);
        Assert.Equal(50, result.IntrinsicHeight);
        Assert.Equal(200, result.ViewBoxWidth);
        Assert.Equal(100, result.ViewBoxHeight);
    }

    [Theory]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>", "svg_script_blocked")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\" onload=\"alert(1)\"/>", "svg_event_handler_blocked")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><image href=\"https://example.test/a.png\"/></svg>", "svg_external_resource_blocked")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><image href=\"file:///c:/secret.txt\"/></svg>", "svg_external_resource_blocked")]
    [InlineData("<!DOCTYPE svg [<!ENTITY xxe SYSTEM \"file:///c:/secret.txt\">]><svg xmlns=\"http://www.w3.org/2000/svg\"/>", "svg_external_entity_blocked")]
    public void Rejects_unsafe_svg_content(string svg, string expectedCode)
    {
        var path = CreateSvg(svg);

        var exception = Assert.Throws<SvgSecurityException>(() => _inspector.Inspect(path, SvgSecurityPolicy.SafeDefault, CancellationToken.None));

        Assert.Equal(expectedCode, exception.ErrorCode);
    }

    [Fact]
    public void Rejects_oversized_svg()
    {
        var path = CreateSvg("<svg xmlns=\"http://www.w3.org/2000/svg\"/>");

        var exception = Assert.Throws<SvgSecurityException>(() => _inspector.Inspect(
            path,
            new SvgSecurityPolicy { MaximumInputBytes = 1 },
            CancellationToken.None));

        Assert.Equal("svg_input_too_large", exception.ErrorCode);
    }

    [Fact]
    public void Rejects_malformed_svg()
    {
        var path = CreateSvg("<svg");

        var exception = Assert.Throws<SvgSecurityException>(() => _inspector.Inspect(path, SvgSecurityPolicy.SafeDefault, CancellationToken.None));

        Assert.Equal("malformed_svg", exception.ErrorCode);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private string CreateSvg(string text)
    {
        var path = Path.Combine(_tempDirectory, Guid.NewGuid().ToString("N") + ".svg");
        File.WriteAllText(path, text);
        return path;
    }
}
