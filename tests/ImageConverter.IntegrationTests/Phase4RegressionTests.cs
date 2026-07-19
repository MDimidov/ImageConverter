using ImageConverter.App.Services;
using ImageConverter.App.ViewModels;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;
using ImageConverter.Core.Interfaces;
using ImageConverter.Infrastructure.FileSystem;
using ImageConverter.Infrastructure.Imaging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImageConverter.IntegrationTests;

public sealed class Phase4RegressionTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ImageConverter.Phase4.Tests", Guid.NewGuid().ToString("N"));
    private readonly NetVipsImageCodecCapabilityService _capabilities = new(NullLogger<NetVipsImageCodecCapabilityService>.Instance);

    public Phase4RegressionTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public void Frame_export_directory_is_exposed_as_the_ui_output_path()
    {
        var directory = Path.Combine(_directory, "animation_converted_frames");
        var item = new FileItemViewModel(new ConversionJob
        {
            SourcePath = Path.Combine(_directory, "animation.gif"),
            FrameExportDirectory = directory
        });

        Assert.Equal(directory, item.OutputPath);
        Assert.Equal(directory, item.FrameExportDirectory);
    }

    [Fact]
    public void File_dialog_filter_includes_phase_five_gif_extension()
    {
        var filter = FileDialogFilterBuilder.Build();

        Assert.Equal(
            [".jpg", ".jpeg", ".png", ".gif", ".webp", ".tif", ".tiff", ".svg", ".heic", ".heif", ".nef", ".cr2"],
            FileDialogFilterBuilder.SupportedExtensions);
        Assert.Contains("Supported image files", filter);
        Assert.Contains("Standard raster images", filter);
        Assert.Contains("HEIC/HEIF images", filter);
        Assert.Contains("SVG images", filter);
        Assert.Contains("Camera RAW images", filter);
        Assert.Contains("*.nef", filter, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("*.cr2", filter, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("All files", filter);
        Assert.Contains("*.gif", filter, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Valid_svg_import_is_ready_without_false_signature_warning()
    {
        var path = Path.Combine(_directory, "valid.svg");
        await File.WriteAllTextAsync(path, "<?xml version=\"1.0\"?>\n<!-- export -->\n<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"120\" height=\"60\"/>");
        var import = CreateImportService();

        var result = await import.ImportFilesAsync([path], CreateSettings(ImageFormat.Png), CancellationToken.None);

        var job = Assert.Single(result.AddedJobs);
        var item = new FileItemViewModel(job);
        Assert.Equal(ImageFormat.Svg, item.SourceFormat);
        Assert.Equal(ConversionStatus.Ready, item.Status);
        Assert.Equal(120, item.Width);
        Assert.Equal(60, item.Height);
        Assert.True(string.IsNullOrEmpty(item.WarningOrError), item.WarningOrError);
    }

    [Fact]
    public async Task Svg_extension_fallback_does_not_retain_intermediate_unsupported_warning_after_secure_inspection()
    {
        var path = Path.Combine(_directory, "valid.svg");
        await File.WriteAllTextAsync(path, "<!--" + new string('x', 9000) + "--><svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"20\"/>");
        var import = CreateImportService();

        var result = await import.ImportFilesAsync([path], CreateSettings(ImageFormat.Png), CancellationToken.None);

        var job = Assert.Single(result.AddedJobs);
        Assert.Equal(ImageFormat.Svg, job.SourceFormat);
        Assert.Equal(ConversionStatus.Ready, job.Status);
        Assert.DoesNotContain("Unsupported or unrecognized", job.WarningOrError ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Svg_extension_mismatch_retains_only_mismatch_warning()
    {
        var path = Path.Combine(_directory, "vector.png");
        await File.WriteAllTextAsync(path, "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"20\"/>");
        var import = CreateImportService();

        var result = await import.ImportFilesAsync([path], CreateSettings(ImageFormat.Png), CancellationToken.None);

        var job = Assert.Single(result.AddedJobs);
        Assert.Equal(ConversionStatus.Ready, job.Status);
        Assert.Equal("Extension does not match detected file signature (Svg).", job.WarningOrError);
    }

    [Theory]
    [InlineData(ImageFormat.Jpeg)]
    [InlineData(ImageFormat.Png)]
    [InlineData(ImageFormat.WebP)]
    public async Task Real_heic_imports_and_converts(ImageFormat outputFormat)
    {
        var capabilities = _capabilities.GetCapabilities();
        Assert.True(capabilities.CanDecodeHeic, string.Join("; ", capabilities.Diagnostics));
        var source = CopyHeicAsset();
        var import = CreateImportService();
        var imported = await import.ImportFilesAsync([source], CreateSettings(outputFormat), CancellationToken.None);
        var job = Assert.Single(imported.AddedJobs);

        Assert.Equal(ImageFormat.Heic, job.SourceFormat);
        Assert.Equal(ConversionStatus.Ready, job.Status);
        Assert.Equal(451, job.SourceWidth);
        Assert.Equal(461, job.SourceHeight);

        var original = await File.ReadAllBytesAsync(source);
        var service = new NetVipsImageConversionService(new FileSignatureFormatDetector(), _capabilities, null, NullLogger<NetVipsImageConversionService>.Instance);
        var conversion = await service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(conversion.Success, conversion.ErrorMessage);
        Assert.True(File.Exists(conversion.OutputPath));
        Assert.Equal(original, await File.ReadAllBytesAsync(source));
    }

    [Fact]
    public async Task Corrupt_heic_fails_safely_without_touching_source()
    {
        var source = Path.Combine(_directory, "corrupt.heic");
        await File.WriteAllBytesAsync(source, [0, 0, 0, 24, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'h', (byte)'e', (byte)'i', (byte)'c', 0, 0, 0, 0]);
        var original = await File.ReadAllBytesAsync(source);
        var job = new ConversionJob
        {
            SourcePath = source,
            SourceFormat = ImageFormat.Heic,
            OutputFormat = ImageFormat.Png,
            SourceSizeBytes = original.Length,
            Settings = CreateSettings(ImageFormat.Png)
        };
        var service = new NetVipsImageConversionService(new FileSignatureFormatDetector(), _capabilities, null, NullLogger<NetVipsImageConversionService>.Instance);

        var result = await service.ConvertAsync(job, null, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal(original, await File.ReadAllBytesAsync(source));
        Assert.False(Directory.Exists(Path.Combine(_directory, "Converted")));
    }

    [Fact]
    public void Capability_probe_reports_real_loader_saver_and_native_path_state()
    {
        var capabilities = _capabilities.GetCapabilities();

        Assert.True(capabilities.CanDecodeHeic, string.Join("; ", capabilities.Diagnostics));
        Assert.False(capabilities.CanEncodeHeic);
        Assert.True(capabilities.HeifLoaderOperationAvailable);
        Assert.True(capabilities.HeifSaverOperationAvailable);
        Assert.False(string.IsNullOrWhiteSpace(capabilities.NativeLibraryPath));
        Assert.Contains("Magick.NET", capabilities.HeicDecoder, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_packaged_heic_decoder_is_reported_without_attempting_decode()
    {
        var source = CopyHeicAsset();
        var unavailable = new UnavailableHeicCapabilities();
        var import = new FileImportService(new NetVipsImageInspector(new FileSignatureFormatDetector(), unavailable));

        var result = await import.ImportFilesAsync([source], CreateSettings(ImageFormat.Png), CancellationToken.None);

        var job = Assert.Single(result.AddedJobs);
        Assert.Equal(ImageFormat.Heic, job.SourceFormat);
        Assert.Equal(ConversionStatus.Unsupported, job.Status);
        Assert.Equal("HEIC/HEIF decoder is not available in the packaged native codec.", job.WarningOrError);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private FileImportService CreateImportService() => new(
        new NetVipsImageInspector(new FileSignatureFormatDetector(), _capabilities));

    private string CopyHeicAsset()
    {
        var source = Path.Combine(AppContext.BaseDirectory, "TestAssets", "rainbow-451x461.heic");
        var destination = Path.Combine(_directory, "rainbow.heic");
        File.Copy(source, destination);
        return destination;
    }

    private static ConversionSettings CreateSettings(ImageFormat outputFormat) => new()
    {
        OutputMode = OutputMode.OneFormatForAll,
        OutputFormat = outputFormat,
        PresetName = "balanced",
        Quality = 82,
        Resize = ResizeSettings.None
    };

    private sealed class UnavailableHeicCapabilities : IImageCodecCapabilityService
    {
        private static readonly ImageCodecCapabilities Capabilities = new()
        {
            CanDecodeHeic = false,
            CanEncodeHeic = false,
            CanRasterizeSvg = true
        };

        public ImageCodecCapabilities GetCapabilities() => Capabilities;

        public bool CanDecode(ImageFormat format) => Capabilities.CanDecode(format);

        public bool CanEncode(ImageFormat format) => Capabilities.CanEncode(format);
    }
}
