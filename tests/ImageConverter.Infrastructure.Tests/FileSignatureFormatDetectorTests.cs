using ImageConverter.Core.Enums;
using ImageConverter.Infrastructure.Imaging;

namespace ImageConverter.Infrastructure.Tests;

public sealed class FileSignatureFormatDetectorTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), "ImageConverter.Tests", Guid.NewGuid().ToString("N"));

    public FileSignatureFormatDetectorTests()
    {
        Directory.CreateDirectory(_tempDirectory);
    }

    [Theory]
    [InlineData("GIF87a")]
    [InlineData("GIF89a")]
    public async Task Detects_both_gif_signatures(string signature)
    {
        var path = CreateFile("sample.gif", System.Text.Encoding.ASCII.GetBytes(signature + "0000"));
        var result = await new FileSignatureFormatDetector().DetectAsync(path, CancellationToken.None);
        Assert.Equal(ImageFormat.Gif, result.Format);
        Assert.True(result.IsSupported);
    }

    [Theory]
    [InlineData("sample.jpg", new byte[] { 0xFF, 0xD8, 0xFF }, ImageFormat.Jpeg)]
    [InlineData("sample.png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, ImageFormat.Png)]
    [InlineData("sample.webp", new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 }, ImageFormat.WebP)]
    [InlineData("sample.tiff", new byte[] { 0x49, 0x49, 0x2A, 0x00 }, ImageFormat.Tiff)]
    public async Task Detects_supported_formats_by_signature(string fileName, byte[] header, ImageFormat expectedFormat)
    {
        var path = CreateFile(fileName, header);
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(expectedFormat, result.Format);
        Assert.True(result.IsSupported);
    }

    [Fact]
    public async Task Reports_extension_signature_mismatch()
    {
        var path = CreateFile("mismatch.png", [0xFF, 0xD8, 0xFF]);
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Jpeg, result.Format);
        Assert.True(result.HasExtensionMismatch);
    }

    [Fact]
    public async Task Detects_heic_brand_from_ftyp_box()
    {
        var path = CreateFile("sample.bin", CreateFtyp("heic"));
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Heic, result.Format);
        Assert.True(result.IsSupported);
    }

    [Fact]
    public async Task Detects_heif_brand_from_ftyp_box()
    {
        var path = CreateFile("sample.bin", CreateFtyp("mif1"));
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Heif, result.Format);
        Assert.True(result.IsSupported);
    }

    [Fact]
    public async Task Rejects_generic_bmff_container()
    {
        var path = CreateFile("sample.mp4", CreateFtyp("isom"));
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Unknown, result.Format);
        Assert.False(result.IsSupported);
    }

    [Fact]
    public async Task Detects_svg_with_xml_declaration()
    {
        var path = CreateTextFile("diagram.svg", "<?xml version=\"1.0\"?><svg xmlns=\"http://www.w3.org/2000/svg\"/>");
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Svg, result.Format);
        Assert.True(result.IsSupported);
    }

    [Fact]
    public async Task Detects_svg_with_bom_and_whitespace()
    {
        var path = CreateTextFile("diagram.svg", "\uFEFF  \r\n<svg xmlns=\"http://www.w3.org/2000/svg\"/>");
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Svg, result.Format);
        Assert.True(result.IsSupported);
    }

    [Fact]
    public async Task Detects_svg_after_comments_and_common_namespace_declarations()
    {
        var path = CreateTextFile(
            "diagram.svg",
            "<?xml version=\"1.0\"?>\n<!-- exported -->\n<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"/>");
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Svg, result.Format);
        Assert.True(result.IsSupported);
        Assert.Null(result.Warning);
    }

    [Fact]
    public async Task Does_not_classify_ordinary_xml_containing_inline_svg()
    {
        var path = CreateTextFile("document.xml", "<?xml version=\"1.0\"?><document><svg xmlns=\"http://www.w3.org/2000/svg\"/></document>");
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Unknown, result.Format);
        Assert.False(result.IsSupported);
    }

    [Fact]
    public async Task Does_not_classify_html_with_inline_svg()
    {
        var path = CreateTextFile("page.html", "<html><body><svg></svg></body></html>");
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Unknown, result.Format);
        Assert.False(result.IsSupported);
    }

    [Fact]
    public async Task Reports_unsupported_signature_without_throwing()
    {
        var path = CreateFile("unknown.bin", [0x00, 0x11, 0x22, 0x33]);
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Unknown, result.Format);
        Assert.False(result.IsSupported);
    }

    [Fact]
    public async Task Gif_is_supported_in_phase_five()
    {
        var path = CreateFile("sample.gif", [0x47, 0x49, 0x46, 0x38, 0x39, 0x61]);
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Gif, result.Format);
        Assert.True(result.IsSupported);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private string CreateFile(string fileName, byte[] bytes)
    {
        var path = Path.Combine(_tempDirectory, fileName);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private string CreateTextFile(string fileName, string text)
    {
        var path = Path.Combine(_tempDirectory, fileName);
        File.WriteAllText(path, text);
        return path;
    }

    private static byte[] CreateFtyp(string brand)
    {
        var bytes = new byte[24];
        bytes[3] = 24;
        bytes[4] = (byte)'f';
        bytes[5] = (byte)'t';
        bytes[6] = (byte)'y';
        bytes[7] = (byte)'p';
        WriteBrand(bytes, 8, brand);
        WriteBrand(bytes, 16, brand);
        return bytes;
    }

    private static void WriteBrand(byte[] bytes, int offset, string brand)
    {
        for (var i = 0; i < 4; i++)
        {
            bytes[offset + i] = (byte)brand[i];
        }
    }
}
