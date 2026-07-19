using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Infrastructure.Imaging;
using Moq;
using NetVips;

namespace ImageConverter.Infrastructure.Tests;

public sealed class NetVipsImageInspectorAnimationRegressionTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ImageConverter.Inspector.Tests", Guid.NewGuid().ToString("N"));

    public NetVipsImageInspectorAnimationRegressionTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public async Task Static_png_is_loaded_without_multipage_argument()
    {
        var path = Path.Combine(_directory, "static.png");
        using (var image = Image.Black(3, 2)) image.Pngsave(path);

        var detector = new Mock<IFileFormatDetector>();
        detector.Setup(value => value.DetectAsync(path, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DetectedFileFormat { Format = ImageFormat.Png, IsSupported = true, Extension = ".png" });
        var capabilities = new Mock<IImageCodecCapabilityService>();
        capabilities.Setup(value => value.CanDecode(ImageFormat.Png)).Returns(true);

        var result = await new NetVipsImageInspector(detector.Object, capabilities.Object).InspectAsync(path, CancellationToken.None);

        Assert.True(result.IsSupported, result.WarningOrError);
        Assert.Equal(3, result.Width);
        Assert.Equal(2, result.Height);
        Assert.False(result.Animation.IsAnimated);
        Assert.Equal(1, result.Animation.FrameCount);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}
