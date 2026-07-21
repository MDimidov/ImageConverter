using ImageConverter.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace ImageConverter.Infrastructure.Tests;

public sealed class JsonSettingsServiceTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), "ImageConverter.Settings.Tests", Guid.NewGuid().ToString("N"));

    public JsonSettingsServiceTests()
    {
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public async Task Invalid_json_returns_defaults()
    {
        var path = Path.Combine(_tempDirectory, "settings.json");
        await File.WriteAllTextAsync(path, "{ invalid json");

        var logger = new Mock<ILogger<JsonSettingsService>>();
        var service = new JsonSettingsService(logger.Object, path);

        var result = await service.LoadAsync(CancellationToken.None);

        Assert.Equal("Small File", result.Conversion.DefaultPreset);
        Assert.Equal(ImageConverter.Core.Enums.AnimationPolicy.KeepAnimation, result.Animation.DefaultPolicy);
        Assert.Equal(ImageConverter.Core.Enums.ImageFormat.WebP, result.Animation.DefaultFrameExportFormat);
        Assert.Equal(ImageConverter.Core.Enums.ImageFormat.WebP, result.Conversion.DefaultOutputFormat);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
