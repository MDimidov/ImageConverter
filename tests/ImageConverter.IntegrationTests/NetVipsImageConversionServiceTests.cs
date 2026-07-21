using ImageConverter.App.ViewModels;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;
using ImageConverter.Infrastructure.FileSystem;
using ImageConverter.Infrastructure.Imaging;
using Microsoft.Extensions.Logging.Abstractions;
using NetVips;

namespace ImageConverter.IntegrationTests;

public sealed class NetVipsImageConversionServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ImageConverter.Integration.Tests", Guid.NewGuid().ToString("N"));
    private readonly NetVipsImageConversionService _service;

    public NetVipsImageConversionServiceTests()
    {
        Directory.CreateDirectory(_directory);
        _service = new NetVipsImageConversionService(new FileSignatureFormatDetector(), NullLogger<NetVipsImageConversionService>.Instance);
    }

    [Theory]
    [InlineData(ImageFormat.Jpeg, ".jpg", ImageFormat.Png)]
    [InlineData(ImageFormat.Png, ".png", ImageFormat.WebP)]
    [InlineData(ImageFormat.WebP, ".webp", ImageFormat.Jpeg)]
    [InlineData(ImageFormat.Tiff, ".tif", ImageFormat.Png)]
    public async Task Converts_between_standard_raster_formats(ImageFormat sourceFormat, string extension, ImageFormat outputFormat)
    {
        var source = Path.Combine(_directory, "sample" + extension);
        SaveTestImage(source, sourceFormat, withAlpha: false, width: 64, height: 40);
        var job = CreateJob(source, sourceFormat, outputFormat);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.NotNull(result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));
        Assert.Equal(64, result.OutputWidth);
        Assert.Equal(40, result.OutputHeight);
        Assert.Contains(Path.Combine(_directory, "Converted"), result.OutputPath);
    }

    [Fact]
    public async Task Preserve_original_format_uses_detected_source_format()
    {
        var source = Path.Combine(_directory, "preserve.png");
        SaveTestImage(source, ImageFormat.Png, withAlpha: false, width: 32, height: 32);
        var job = CreateJob(source, ImageFormat.Png, ImageFormat.Jpeg);
        job.Settings.OutputMode = OutputMode.PreserveOriginalFormat;

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(".png", Path.GetExtension(result.OutputPath));
    }

    [Fact]
    public async Task Png_to_jpeg_with_alpha_flattens_and_warns()
    {
        var source = Path.Combine(_directory, "alpha.png");
        SaveTestImage(source, ImageFormat.Png, withAlpha: true, width: 30, height: 20);
        var job = CreateJob(source, ImageFormat.Png, ImageFormat.Jpeg);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Single(result.Warnings);
        Assert.Equal(NetVipsImageConversionService.TransparencyRemovedWarning, result.Warnings[0]);
    }

    [Fact]
    public async Task Opaque_png_to_jpeg_returns_no_transparency_warning()
    {
        var source = Path.Combine(_directory, "opaque.png");
        SaveTestImage(source, ImageFormat.Png, withAlpha: false, width: 30, height: 20);
        var job = CreateJob(source, ImageFormat.Png, ImageFormat.Jpeg);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.DoesNotContain(result.Warnings, IsTransparencyWarning);
    }

    [Fact]
    public async Task Transparent_png_to_webp_returns_no_transparency_warning()
    {
        var source = Path.Combine(_directory, "alpha-webp-source.png");
        SaveTestImage(source, ImageFormat.Png, withAlpha: true, width: 30, height: 20);
        var job = CreateJob(source, ImageFormat.Png, ImageFormat.WebP);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.DoesNotContain(result.Warnings, IsTransparencyWarning);
    }

    [Fact]
    public async Task Palette_png_with_transparency_to_jpeg_warns()
    {
        var source = Path.Combine(_directory, "palette-alpha.png");
        SavePalettePngWithTransparency(source);
        var job = CreateJob(source, ImageFormat.Png, ImageFormat.Jpeg);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Single(result.Warnings);
        Assert.Equal(NetVipsImageConversionService.TransparencyRemovedWarning, result.Warnings[0]);
    }

    [Fact]
    public async Task Webp_with_alpha_to_jpeg_warns()
    {
        var source = Path.Combine(_directory, "alpha.webp");
        SaveTestImage(source, ImageFormat.WebP, withAlpha: true, width: 30, height: 20);
        var job = CreateJob(source, ImageFormat.WebP, ImageFormat.Jpeg);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Single(result.Warnings);
        Assert.Equal(NetVipsImageConversionService.TransparencyRemovedWarning, result.Warnings[0]);
    }

    [Fact]
    public async Task Tiff_with_alpha_to_jpeg_warns_where_supported()
    {
        var source = Path.Combine(_directory, "alpha.tif");
        SaveTestImage(source, ImageFormat.Tiff, withAlpha: true, width: 30, height: 20);
        var job = CreateJob(source, ImageFormat.Tiff, ImageFormat.Jpeg);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Single(result.Warnings);
        Assert.Equal(NetVipsImageConversionService.TransparencyRemovedWarning, result.Warnings[0]);
    }

    [Fact]
    public async Task Successful_conversion_with_warning_can_be_propagated_to_view_model()
    {
        var source = Path.Combine(_directory, "view-model-alpha.png");
        SaveTestImage(source, ImageFormat.Png, withAlpha: true, width: 30, height: 20);
        var job = CreateJob(source, ImageFormat.Png, ImageFormat.Jpeg);
        var file = new FileItemViewModel(job);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        job.Status = ConversionStatus.Completed;
        job.WarningOrError = string.Join("; ", result.Warnings);
        file.RefreshResultProperties();

        Assert.Equal(ConversionStatus.Completed, file.Status);
        Assert.Equal(NetVipsImageConversionService.TransparencyRemovedWarning, file.WarningOrError);
    }

    [Fact]
    public async Task Resizes_by_maximum_long_edge()
    {
        var source = Path.Combine(_directory, "large.jpg");
        SaveTestImage(source, ImageFormat.Jpeg, withAlpha: false, width: 120, height: 60);
        var job = CreateJob(source, ImageFormat.Jpeg, ImageFormat.Png);
        job.Settings.Resize = new ResizeSettings { Enabled = true, MaxLongEdge = 30 };

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(30, result.OutputWidth);
        Assert.Equal(15, result.OutputHeight);
    }

    [Fact]
    public async Task Corrupted_input_fails_without_output()
    {
        var source = Path.Combine(_directory, "broken.jpg");
        await File.WriteAllBytesAsync(source, [0xFF, 0xD8, 0xFF, 0x00, 0x00]);
        var job = CreateJob(source, ImageFormat.Jpeg, ImageFormat.Png);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.False(result.Success);
        Assert.False(Directory.Exists(Path.Combine(_directory, "Converted")));
    }

    [Fact]
    public async Task Cancellation_returns_cancelled_result()
    {
        var source = Path.Combine(_directory, "cancel.jpg");
        SaveTestImage(source, ImageFormat.Jpeg, withAlpha: false, width: 64, height: 64);
        var job = CreateJob(source, ImageFormat.Jpeg, ImageFormat.Png);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await _service.ConvertAsync(job, null, cts.Token);

        Assert.Equal("cancelled", result.ErrorCode);
    }

    [Theory]
    [InlineData(ImageFormat.Png, ".png")]
    [InlineData(ImageFormat.Jpeg, ".jpg")]
    [InlineData(ImageFormat.WebP, ".webp")]
    [InlineData(ImageFormat.Tiff, ".tif")]
    public async Task Converts_svg_to_raster_formats(ImageFormat outputFormat, string expectedExtension)
    {
        RequireSvgRasterization();
        var source = Path.Combine(_directory, "diagram.svg");
        await File.WriteAllTextAsync(source, "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"80\" height=\"40\"><rect width=\"80\" height=\"40\" fill=\"red\"/></svg>");
        var job = CreateJob(source, ImageFormat.Svg, outputFormat);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(expectedExtension, Path.GetExtension(result.OutputPath));
        Assert.Equal(80, result.OutputWidth);
        Assert.Equal(40, result.OutputHeight);
    }

    [Fact]
    public async Task Verified_smaller_svg_conversion_replaces_source()
    {
        RequireSvgRasterization();
        var source = Path.Combine(_directory, "replace-diagram.svg");
        await File.WriteAllTextAsync(
            source,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"80\" height=\"40\"><!--{new string('x', 20_000)}--><rect width=\"80\" height=\"40\" fill=\"red\"/></svg>");
        var job = CreateJob(source, ImageFormat.Svg, ImageFormat.WebP);
        job.Settings.ReplacementPolicy = new ReplacementPolicy
        {
            ReplaceOriginal = true,
            ReplaceOnlyIfSmaller = true,
            CreateBackup = true
        };

        var result = await CreateReplacementService().ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.True(result.ReplacementPerformed, result.ReplacementMessage);
        Assert.False(File.Exists(source));
        Assert.NotNull(result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));
        Assert.Equal(".webp", Path.GetExtension(result.OutputPath));
    }

    [Fact]
    public async Task Svg_without_dimensions_uses_fallback_canvas()
    {
        RequireSvgRasterization();
        var source = Path.Combine(_directory, "fallback.svg");
        await File.WriteAllTextAsync(source, "<svg xmlns=\"http://www.w3.org/2000/svg\"><rect width=\"100%\" height=\"100%\" fill=\"red\"/></svg>");
        var job = CreateJob(source, ImageFormat.Svg, ImageFormat.Png);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(1920, result.OutputWidth);
        Assert.Equal(1080, result.OutputHeight);
        Assert.Contains(ImageConverter.Core.Conversion.SvgDimensionResolver.FallbackWarning, result.Warnings);
    }

    [Fact]
    public async Task Unsafe_svg_fails_per_file_without_output()
    {
        var source = Path.Combine(_directory, "unsafe.svg");
        await File.WriteAllTextAsync(source, "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>");
        var job = CreateJob(source, ImageFormat.Svg, ImageFormat.Png);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal("svg_script_blocked", result.ErrorCode);
    }

    [Fact]
    public async Task Jpeg_to_heic_is_codec_dependent()
    {
        var capabilities = new NetVipsImageCodecCapabilityService(NullLogger<NetVipsImageCodecCapabilityService>.Instance).GetCapabilities();
        if (!capabilities.CanEncodeHeic)
        {
            var unavailableSource = Path.Combine(_directory, "heic-unavailable-source.jpg");
            SaveTestImage(unavailableSource, ImageFormat.Jpeg, withAlpha: false, width: 32, height: 24);
            var unavailableJob = CreateJob(unavailableSource, ImageFormat.Jpeg, ImageFormat.Heic);

            var unavailableResult = await _service.ConvertAsync(unavailableJob, null, CancellationToken.None);

            Assert.False(unavailableResult.Success);
            Assert.Equal("heic_encoder_unavailable", unavailableResult.ErrorCode);
            return;
        }

        var source = Path.Combine(_directory, "heic-output-source.jpg");
        SaveTestImage(source, ImageFormat.Jpeg, withAlpha: false, width: 32, height: 24);
        var job = CreateJob(source, ImageFormat.Jpeg, ImageFormat.Heic);

        var result = await _service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(".heic", Path.GetExtension(result.OutputPath));
    }

    [Fact]
    public async Task Cross_format_replacement_replaces_source_after_verification_and_backup()
    {
        var source = Path.Combine(_directory, "replace-cross-format.png");
        using (var noise = Image.Gaussnoise(800, 600, mean: 128, sigma: 40))
        using (var rgb = noise.Bandjoin([noise, noise]).Copy(interpretation: Enums.Interpretation.Srgb))
        {
            rgb.Pngsave(source, compression: 1);
        }
        var originalBytes = await File.ReadAllBytesAsync(source);
        var service = CreateReplacementService();
        var job = CreateJob(source, ImageFormat.Png, ImageFormat.Jpeg);
        job.Settings.ReplacementPolicy = new ReplacementPolicy
        {
            ReplaceOriginal = true,
            ReplaceOnlyIfSmaller = true,
            CreateBackup = true
        };

        var result = await service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.True(result.ReplacementPerformed, result.ReplacementMessage);
        Assert.Equal(ReplacementDecision.Replaced, result.ReplacementDecision);
        Assert.NotNull(result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));
        Assert.Equal(".jpg", Path.GetExtension(result.OutputPath));
        Assert.False(File.Exists(source));
        Assert.NotNull(result.BackupPath);
        Assert.Equal(originalBytes, await File.ReadAllBytesAsync(result.BackupPath!));
    }

    [Fact]
    public async Task Same_format_replacement_with_backup_succeeds()
    {
        var source = Path.Combine(_directory, "replace-same-format.jpg");
        SaveTestImage(source, ImageFormat.Jpeg, withAlpha: false, width: 40, height: 30);
        var service = CreateReplacementService();
        var job = CreateJob(source, ImageFormat.Jpeg, ImageFormat.Jpeg);
        job.Settings.ReplacementPolicy = new ReplacementPolicy
        {
            ReplaceOriginal = true,
            ReplaceOnlyIfSmaller = false,
            CreateBackup = true,
            BackupFolderName = "Backup"
        };

        var result = await service.ConvertAsync(job, null, CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.True(result.ReplacementPerformed);
        Assert.Equal(ReplacementDecision.Replaced, result.ReplacementDecision);
        Assert.Equal(source, result.OutputPath);
        Assert.NotNull(result.BackupPath);
        Assert.True(File.Exists(result.BackupPath));
        Assert.StartsWith(Path.Combine(_directory, "Backup"), result.BackupPath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Same_format_replacement_access_failure_preserves_source_and_converted_output()
    {
        var source = Path.Combine(_directory, "replace-readonly.jpg");
        SaveTestImage(source, ImageFormat.Jpeg, withAlpha: false, width: 40, height: 30);
        var originalBytes = await File.ReadAllBytesAsync(source);
        File.SetAttributes(source, File.GetAttributes(source) | FileAttributes.ReadOnly);
        var service = CreateReplacementService();
        var job = CreateJob(source, ImageFormat.Jpeg, ImageFormat.Jpeg);
        job.Settings.ReplacementPolicy = new ReplacementPolicy
        {
            ReplaceOriginal = true,
            ReplaceOnlyIfSmaller = false,
            CreateBackup = true
        };

        try
        {
            var result = await service.ConvertAsync(job, null, CancellationToken.None);

            Assert.True(result.Success, result.ErrorMessage);
            Assert.False(result.ReplacementPerformed);
            Assert.Equal(ReplacementDecision.Failed, result.ReplacementDecision);
            Assert.Contains("Failed", result.Warnings[0]);
            Assert.NotNull(result.OutputPath);
            Assert.True(File.Exists(result.OutputPath));
            Assert.Equal(originalBytes, await File.ReadAllBytesAsync(source));
        }
        finally
        {
            File.SetAttributes(source, File.GetAttributes(source) & ~FileAttributes.ReadOnly);
        }
    }

    [Fact]
    public async Task Phase8_rotation_crop_and_source_safety_work_end_to_end()
    {
        var source=Path.Combine(_directory,"phase8-transform.jpg");SaveTestImage(source,ImageFormat.Jpeg,false,120,80);var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(source)));var job=CreateJob(source,ImageFormat.Jpeg,ImageFormat.Png);job.Settings.Transform=new TransformSettings{Rotation=RotationMode.Clockwise90,CropMode=CropMode.CustomRectangle,Crop=new CropRectangle{X=0,Y=0,Width=.5,Height=1}};var result=await _service.ConvertAsync(job,null,CancellationToken.None);Assert.True(result.Success,result.ErrorMessage);Assert.Equal(40,result.OutputWidth);Assert.Equal(120,result.OutputHeight);Assert.Equal(hash,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(source))));
    }

    [Fact]
    public async Task Phase8_png_image_watermark_preserves_conversion_and_source()
    {
        var source=Path.Combine(_directory,"phase8-source.png");var mark=Path.Combine(_directory,"mark.png");SaveTestImage(source,ImageFormat.Png,true,160,100);SaveTestImage(mark,ImageFormat.Png,true,20,10);var original=await File.ReadAllBytesAsync(source);var job=CreateJob(source,ImageFormat.Png,ImageFormat.Png);job.Settings.Watermark=new WatermarkSettings{Enabled=true,Type=WatermarkType.Image,ImagePath=mark,Opacity=.7,ImageScalePercentage=25};var result=await _service.ConvertAsync(job,null,CancellationToken.None);Assert.True(result.Success,result.ErrorMessage);Assert.Equal(original,await File.ReadAllBytesAsync(source));Assert.True(new FileInfo(result.OutputPath!).Length>0);
    }

    [Fact]
    public async Task Phase8_text_watermark_supports_unicode()
    {
        var source=Path.Combine(_directory,"phase8-text.png");SaveTestImage(source,ImageFormat.Png,false,240,120);var job=CreateJob(source,ImageFormat.Png,ImageFormat.Png);job.Settings.Watermark=new WatermarkSettings{Enabled=true,Type=WatermarkType.Text,Text="Снимка ✓",FontSize=18,Opacity=.8};var result=await _service.ConvertAsync(job,null,CancellationToken.None);Assert.True(result.Success,result.ErrorMessage);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    Directory.Delete(_directory, recursive: true);
                    break;
                }
                catch (IOException) when (attempt < 4)
                {
                    Thread.Sleep(100);
                }
            }
        }
    }

    private static ConversionJob CreateJob(string source, ImageFormat sourceFormat, ImageFormat outputFormat) => new()
    {
        SourcePath = source,
        SourceFormat = sourceFormat,
        OutputFormat = outputFormat,
        SourceSizeBytes = new FileInfo(source).Length,
        Settings = new ConversionSettings
        {
            OutputMode = OutputMode.OneFormatForAll,
            OutputFormat = outputFormat,
            PresetName = "balanced",
            Quality = 82,
            Resize = ResizeSettings.None
        }
    };

    private static void SaveTestImage(string path, ImageFormat format, bool withAlpha, int width, int height)
    {
        using var black = Image.Black(width, height);
        using var rgb = black.NewFromImage([128.0, 180.0, 220.0]).Copy(interpretation: Enums.Interpretation.Srgb);
        using var image = withAlpha ? rgb.Bandjoin([128.0]) : rgb.Copy();
        switch (format)
        {
            case ImageFormat.Jpeg:
                image.Jpegsave(path, q: 90);
                break;
            case ImageFormat.Png:
                image.Pngsave(path);
                break;
            case ImageFormat.WebP:
                image.Webpsave(path, q: 85);
                break;
            case ImageFormat.Tiff:
                image.Tiffsave(path, compression: Enums.ForeignTiffCompression.Deflate);
                break;
            default:
                throw new NotSupportedException();
        }
    }

    private static void SavePalettePngWithTransparency(string path)
    {
        using var black = Image.Black(24, 24);
        using var rgb = black.NewFromImage([32.0, 160.0, 220.0]).Copy(interpretation: Enums.Interpretation.Srgb);
        using var rgba = rgb.Bandjoin([96.0]);
        rgba.Pngsave(path, palette: true);
    }

    private static bool IsTransparencyWarning(string warning) =>
        string.Equals(warning, NetVipsImageConversionService.TransparencyRemovedWarning, StringComparison.Ordinal);

    private static NetVipsImageConversionService CreateReplacementService() =>
        new(
            new FileSignatureFormatDetector(),
            new SafeFileReplacementService(NullLogger<SafeFileReplacementService>.Instance),
            NullLogger<NetVipsImageConversionService>.Instance);

    private static void RequireSvgRasterization()
    {
        if (!new NetVipsImageCodecCapabilityService(NullLogger<NetVipsImageCodecCapabilityService>.Instance).GetCapabilities().CanRasterizeSvg)
        {
            return;
        }
    }
}
