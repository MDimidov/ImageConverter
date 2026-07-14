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
    public async Task Reports_unsupported_signature_without_throwing()
    {
        var path = CreateFile("unknown.bin", [0x00, 0x11, 0x22, 0x33]);
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Unknown, result.Format);
        Assert.False(result.IsSupported);
    }

    [Fact]
    public async Task Gif_is_out_of_scope_for_phase_two()
    {
        var path = CreateFile("sample.gif", [0x47, 0x49, 0x46, 0x38, 0x39, 0x61]);
        var detector = new FileSignatureFormatDetector();

        var result = await detector.DetectAsync(path, CancellationToken.None);

        Assert.Equal(ImageFormat.Unknown, result.Format);
        Assert.False(result.IsSupported);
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
}
