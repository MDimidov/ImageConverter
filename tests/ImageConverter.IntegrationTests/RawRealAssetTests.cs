using System.Security.Cryptography;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;
using ImageConverter.Infrastructure.Imaging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImageConverter.IntegrationTests;

public sealed class RawRealAssetTests
{
    [Theory(Skip = "Set legally licensed local NEF/CR2 assets and run the documented manual RAW procedure; repository test assets are intentionally not committed.")]
    [InlineData("IMAGECONVERTER_TEST_NEF", ImageFormat.Nef)]
    [InlineData("IMAGECONVERTER_TEST_CR2", ImageFormat.Cr2)]
    public async Task Real_raw_preview_and_full_development_preserve_original(string variable, ImageFormat expectedFormat)
    {
        var source = Environment.GetEnvironmentVariable(variable);
        Assert.False(string.IsNullOrWhiteSpace(source), $"{variable} is not set.");
        Assert.True(File.Exists(source), $"{variable} does not reference an existing file.");
        source = Path.GetFullPath(source!);

        var before = SHA256.HashData(await File.ReadAllBytesAsync(source));
        var backend = new LibRawBackend(NullLogger<LibRawBackend>.Instance);
        var inspector = await backend.InspectAsync(source, default);
        Assert.Equal(expectedFormat, inspector.RawFormat);

        var directory = Path.Combine(Path.GetTempPath(), "ImageConverter.Raw.Integration", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var previewPath = Path.Combine(directory, "preview.jpg");
            var preview = await backend.ProcessAsync(source, previewPath, new RawDevelopmentSettings(), new RawLimits(), null, default);
            Assert.True(preview.Success, preview.ErrorMessage);
            Assert.True(File.Exists(previewPath));

            var fullPath = Path.Combine(directory, "full.tif");
            var full = await backend.ProcessAsync(source, fullPath, new RawDevelopmentSettings { Mode = RawProcessingMode.FullDevelopment }, new RawLimits(), null, default);
            Assert.True(full.Success, full.ErrorMessage);
            Assert.True(File.Exists(fullPath));
            Assert.True(full.Width > 0 && full.Height > 0);
        }
        finally { Directory.Delete(directory, true); }

        Assert.Equal(before, SHA256.HashData(await File.ReadAllBytesAsync(source)));
    }
}
