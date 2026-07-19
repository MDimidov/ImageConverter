using ImageConverter.Core.Conversion;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;
using ImageConverter.Core.Validation;

namespace ImageConverter.Core.Tests;

public sealed class ConversionRulesTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ImageConverter.Core.Tests", Guid.NewGuid().ToString("N"));

    public ConversionRulesTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Theory]
    [InlineData(ImageFormat.Jpeg, ".jpg")]
    [InlineData(ImageFormat.Png, ".png")]
    [InlineData(ImageFormat.WebP, ".webp")]
    [InlineData(ImageFormat.Tiff, ".tif")]
    [InlineData(ImageFormat.Gif, ".gif")]
    public void Maps_output_extensions(ImageFormat format, string extension)
    {
        Assert.Equal(extension, format.GetExtension());
    }

    [Theory]
    [InlineData(4000, 2000, 2000, 2000, 1000)]
    [InlineData(2000, 4000, 2000, 1000, 2000)]
    [InlineData(3000, 3000, 1000, 1000, 1000)]
    public void Calculates_max_long_edge_resize(int width, int height, int maxEdge, int expectedWidth, int expectedHeight)
    {
        var result = ResizeCalculator.Calculate(
            new ImageDimensions(width, height),
            new ResizeSettings { Enabled = true, MaxLongEdge = maxEdge });

        Assert.Equal(new ImageDimensions(expectedWidth, expectedHeight), result);
    }

    [Fact]
    public void Does_not_upscale_smaller_images()
    {
        var result = ResizeCalculator.Calculate(
            new ImageDimensions(800, 600),
            new ResizeSettings { Enabled = true, MaxLongEdge = 1920 });

        Assert.Equal(new ImageDimensions(800, 600), result);
    }

    [Fact]
    public void Rejects_invalid_resize_value()
    {
        void Act() => ResizeCalculator.Calculate(
            new ImageDimensions(800, 600),
            new ResizeSettings { Enabled = true, MaxLongEdge = 0 });

        Assert.Throws<ArgumentOutOfRangeException>(Act);
    }

    [Fact]
    public void Generates_converted_subfolder_path_with_suffix()
    {
        var source = Path.Combine(_directory, "photo.jpg");
        File.WriteAllText(source, "source");
        var generator = new OutputPathGenerator();

        var result = generator.CreateDestinationPath(source, ImageFormat.WebP);

        Assert.Equal(Path.Combine(_directory, "Converted", "photo_converted.webp"), result);
        Assert.NotEqual(source, result);
    }

    [Fact]
    public void Auto_renames_conflicts()
    {
        var source = Path.Combine(_directory, "photo.jpg");
        var converted = Path.Combine(_directory, "Converted");
        Directory.CreateDirectory(converted);
        File.WriteAllText(source, "source");
        File.WriteAllText(Path.Combine(converted, "photo_converted.webp"), "existing");
        File.WriteAllText(Path.Combine(converted, "photo_converted_1.webp"), "existing");
        var generator = new OutputPathGenerator();

        var result = generator.CreateDestinationPath(source, ImageFormat.WebP);

        Assert.Equal(Path.Combine(converted, "photo_converted_2.webp"), result);
    }

    [Fact]
    public void Calculates_reduction_percentage()
    {
        Assert.Equal(75, ConversionMath.CalculateReductionPercentage(1000, 250));
    }

    [Fact]
    public void Phase_five_supports_gif_source()
    {
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Gif));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
