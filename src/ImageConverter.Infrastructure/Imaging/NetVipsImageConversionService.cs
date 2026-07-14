using System.Diagnostics;
using ImageConverter.Core.Conversion;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Core.Validation;
using Microsoft.Extensions.Logging;
using NetVips;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class NetVipsImageConversionService : IImageConversionService
{
    public const string TransparencyRemovedWarning = "Transparency was removed because JPEG does not support an alpha channel. A white background was applied.";

    private readonly IFileFormatDetector _fileFormatDetector;
    private readonly ILogger<NetVipsImageConversionService> _logger;
    private readonly OutputPathGenerator _outputPathGenerator = new();

    public NetVipsImageConversionService(
        IFileFormatDetector fileFormatDetector,
        ILogger<NetVipsImageConversionService> logger)
    {
        _fileFormatDetector = fileFormatDetector;
        _logger = logger;
        NetVips.Cache.MaxFiles = 0;
        NetVips.Cache.Max = 0;
    }

    public async Task<ConversionResult> ConvertAsync(
        ConversionJob job,
        IProgress<ConversionProgress>? progress,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        string? tempPath = null;

        try
        {
            Report(progress, ConversionStatus.Validating, "Validating source file.");
            cancellationToken.ThrowIfCancellationRequested();

            if (!File.Exists(job.SourcePath))
            {
                return Fail("missing_source_file", "Source file does not exist.");
            }

            var sourceInfo = new FileInfo(job.SourcePath);
            var detected = await _fileFormatDetector.DetectAsync(job.SourcePath, cancellationToken);
            if (!OutputFormatRules.IsSupportedSourceFormat(detected.Format))
            {
                return Fail("unsupported_format", "Unsupported source format.");
            }

            var outputFormat = OutputFormatRules.ResolveOutputFormat(
                job.Settings.OutputMode,
                job.OutputFormat,
                detected.Format);

            if (!OutputFormatRules.IsSupportedOutputFormat(outputFormat))
            {
                return Fail("unsupported_output_format", "Unsupported output format.");
            }

            Report(progress, ConversionStatus.Reading, "Reading source image.");
            ImageDimensions sourceDimensions;
            ImageDimensions expectedDimensions;
            using (var header = await Task.Run(() => Image.NewFromFile(job.SourcePath, access: Enums.Access.Sequential), cancellationToken))
            {
                sourceDimensions = new ImageDimensions(header.Width, header.Height);
                expectedDimensions = ResizeCalculator.Calculate(sourceDimensions, job.Settings.Resize);
            }

            var warnings = new List<string>();
            var hasAlpha = false;

            tempPath = Path.Combine(Path.GetTempPath(), "ImageConverter", Guid.NewGuid().ToString("N") + outputFormat.GetExtension());
            Directory.CreateDirectory(Path.GetDirectoryName(tempPath)!);

            Report(progress, ConversionStatus.Decoding, "Decoding image.");
            using (var loaded = await Task.Run(() => Image.NewFromFile(job.SourcePath, access: Enums.Access.Random), cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();

                Report(progress, ConversionStatus.Transforming, "Applying transforms.");
                using var oriented = loaded.Autorot();
                hasAlpha = HasAlphaChannel(oriented);
                job.HasTransparency = hasAlpha;

                if (WillDiscardTransparency(outputFormat, hasAlpha))
                {
                    warnings.Add(TransparencyRemovedWarning);
                }

                using var resized = ResizeIfNeeded(oriented, sourceDimensions, expectedDimensions);
                using var encodedImage = FlattenForJpegIfNeeded(resized, outputFormat, hasAlpha);

                Report(progress, ConversionStatus.Encoding, "Encoding output.");
                await Task.Run(() => Save(encodedImage, tempPath, outputFormat, job.Settings), cancellationToken);
            }

            ReleaseNativeHandles();
            Report(progress, ConversionStatus.Verifying, "Verifying output.");
            var verification = await VerifyAsync(tempPath, job.SourcePath, outputFormat, expectedDimensions, cancellationToken);
            ReleaseNativeHandles();
            if (!verification.Success)
            {
                return Fail("verification_failed", verification.ErrorMessage ?? "Output verification failed.");
            }

            var destinationPath = _outputPathGenerator.CreateDestinationPath(job.SourcePath, outputFormat);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            if (string.Equals(Path.GetFullPath(destinationPath), Path.GetFullPath(job.SourcePath), StringComparison.OrdinalIgnoreCase))
            {
                return Fail("invalid_output_path", "Output path would overwrite the source file.");
            }

            File.Move(tempPath, destinationPath);
            tempPath = null;

            var outputInfo = new FileInfo(destinationPath);
            var reduction = ConversionMath.CalculateReductionPercentage(sourceInfo.Length, outputInfo.Length);
            stopwatch.Stop();

            _logger.LogInformation(
                "Converted {SourcePath} from {SourceFormat} to {OutputFormat}. Preset {Preset}. Source {SourceWidth}x{SourceHeight}, output {OutputWidth}x{OutputHeight}. Source bytes {SourceBytes}, output bytes {OutputBytes}, duration {DurationMs}ms, warnings {Warnings}.",
                job.SourcePath,
                detected.Format,
                outputFormat,
                job.Settings.PresetName,
                sourceDimensions.Width,
                sourceDimensions.Height,
                expectedDimensions.Width,
                expectedDimensions.Height,
                sourceInfo.Length,
                outputInfo.Length,
                stopwatch.ElapsedMilliseconds,
                string.Join("; ", warnings));

            Report(progress, ConversionStatus.Completed, "Completed.");
            return new ConversionResult
            {
                Success = true,
                OutputPath = destinationPath,
                OutputSizeBytes = outputInfo.Length,
                ReductionPercentage = reduction,
                OutputWidth = expectedDimensions.Width,
                OutputHeight = expectedDimensions.Height,
                Warnings = warnings
            };
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Conversion cancelled for {SourcePath}.", job.SourcePath);
            return new ConversionResult
            {
                ErrorCode = "cancelled",
                ErrorMessage = "Conversion was cancelled."
            };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "File system failure while converting {SourcePath}.", job.SourcePath);
            return Fail("file_system_error", exception.Message);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Conversion failed for {SourcePath}.", job.SourcePath);
            return Fail("conversion_failed", exception.Message);
        }
        finally
        {
            if (tempPath is not null && File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(exception, "Failed to delete temporary conversion output {TempPath}.", tempPath);
                }
            }
        }
    }

    private static Image ResizeIfNeeded(Image image, ImageDimensions source, ImageDimensions expected)
    {
        if (source == expected)
        {
            return image.Copy();
        }

        return image.Resize(expected.Width / (double)source.Width, vscale: expected.Height / (double)source.Height, kernel: Enums.Kernel.Lanczos3);
    }

    private static Image FlattenForJpegIfNeeded(Image image, ImageFormat outputFormat, bool hasAlpha)
    {
        if (outputFormat != ImageFormat.Jpeg || !hasAlpha)
        {
            return image.Copy();
        }

        return image.Flatten(background: [255.0, 255.0, 255.0]);
    }

    private static bool HasAlphaChannel(Image image) => image.HasAlpha();

    private static bool WillDiscardTransparency(ImageFormat outputFormat, bool hasAlpha) =>
        hasAlpha && outputFormat == ImageFormat.Jpeg;

    private static void Save(Image image, string path, ImageFormat format, ConversionSettings settings)
    {
        var keep = settings.MetadataPolicy == MetadataPolicy.RemoveAll ? Enums.ForeignKeep.None : Enums.ForeignKeep.All;
        switch (format)
        {
            case ImageFormat.Jpeg:
                image.Jpegsave(path, q: settings.Quality, interlace: false, keep: keep);
                break;
            case ImageFormat.Png:
                image.Pngsave(path, compression: settings.MetadataPolicy == MetadataPolicy.RemoveAll ? 9 : 6, interlace: false, keep: keep);
                break;
            case ImageFormat.WebP:
                image.Webpsave(path, q: settings.Quality, keep: keep, lossless: false);
                break;
            case ImageFormat.Tiff:
                image.Tiffsave(path, compression: Enums.ForeignTiffCompression.Deflate, keep: keep);
                break;
            default:
                throw new NotSupportedException($"Unsupported output format: {format}.");
        }
    }

    private static async Task<(bool Success, string? ErrorMessage)> VerifyAsync(
        string path,
        string sourcePath,
        ImageFormat expectedFormat,
        ImageDimensions expectedDimensions,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(path) || new FileInfo(path).Length <= 0)
        {
            return (false, "Output file was not created or is empty.");
        }

        if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(sourcePath), StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Output path matches source path.");
        }

        using var output = await Task.Run(() => Image.NewFromFile(path, access: Enums.Access.Sequential), cancellationToken);
        if (output.Width <= 0 || output.Height <= 0)
        {
            return (false, "Output dimensions are invalid.");
        }

        if (output.Width != expectedDimensions.Width || output.Height != expectedDimensions.Height)
        {
            return (false, "Output dimensions do not match expected resize result.");
        }

        var loader = output.Get("vips-loader")?.ToString() ?? string.Empty;
        var matches = expectedFormat switch
        {
            ImageFormat.Jpeg => loader.Contains("jpeg", StringComparison.OrdinalIgnoreCase),
            ImageFormat.Png => loader.Contains("png", StringComparison.OrdinalIgnoreCase),
            ImageFormat.WebP => loader.Contains("webp", StringComparison.OrdinalIgnoreCase),
            ImageFormat.Tiff => loader.Contains("tiff", StringComparison.OrdinalIgnoreCase),
            _ => false
        };

        return matches ? (true, null) : (false, $"Output format verification failed. Loader was '{loader}'.");
    }

    private static void Report(IProgress<ConversionProgress>? progress, ConversionStatus status, string message) =>
        progress?.Report(new ConversionProgress { Status = status, Message = message });

    private static void ReleaseNativeHandles()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static ConversionResult Fail(string code, string message) => new()
    {
        ErrorCode = code,
        ErrorMessage = message
    };
}
