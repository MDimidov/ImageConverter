using System.Diagnostics;
using ImageConverter.Core.Conversion;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Core.Validation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NetVips;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class NetVipsImageConversionService : IImageConversionService
{
    public const string TransparencyRemovedWarning = "Transparency was removed because JPEG does not support an alpha channel. A white background was applied.";
    public const string SvgReplacementUnsupportedWarning = "SVG sources are input-only and cannot replace the original source. Raster output was kept in the normal output folder.";

    private readonly IFileFormatDetector _fileFormatDetector;
    private readonly IImageCodecCapabilityService _codecCapabilityService;
    private readonly ISafeFileReplacementService? _safeFileReplacementService;
    private readonly ILogger<NetVipsImageConversionService> _logger;
    private readonly OutputPathGenerator _outputPathGenerator = new();
    private readonly ReplacementPolicyEvaluator _replacementPolicyEvaluator = new();
    private readonly SecureSvgInspector _svgInspector = new();
    private readonly MagickHeicDecoder _heicDecoder = new();

    public NetVipsImageConversionService(
        IFileFormatDetector fileFormatDetector,
        ILogger<NetVipsImageConversionService> logger)
        : this(fileFormatDetector, new NetVipsImageCodecCapabilityService(NullLogger<NetVipsImageCodecCapabilityService>.Instance), null, logger)
    {
    }

    public NetVipsImageConversionService(
        IFileFormatDetector fileFormatDetector,
        ISafeFileReplacementService? safeFileReplacementService,
        ILogger<NetVipsImageConversionService> logger)
        : this(fileFormatDetector, new NetVipsImageCodecCapabilityService(NullLogger<NetVipsImageCodecCapabilityService>.Instance), safeFileReplacementService, logger)
    {
    }

    public NetVipsImageConversionService(
        IFileFormatDetector fileFormatDetector,
        IImageCodecCapabilityService codecCapabilityService,
        ISafeFileReplacementService? safeFileReplacementService,
        ILogger<NetVipsImageConversionService> logger)
    {
        _fileFormatDetector = fileFormatDetector;
        _codecCapabilityService = codecCapabilityService;
        _safeFileReplacementService = safeFileReplacementService;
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

            if (!_codecCapabilityService.CanDecode(detected.Format))
            {
                return detected.Format switch
                {
                    ImageFormat.Heic or ImageFormat.Heif => Fail("heic_decoder_unavailable", "HEIC/HEIF decoder is not available in the packaged native codec."),
                    ImageFormat.Svg => Fail("svg_rasterizer_unavailable", "SVG rasterization is not available in the packaged native codec."),
                    _ => Fail("decoder_unavailable", "Decoder is not available for this source format.")
                };
            }

            var outputFormat = OutputFormatRules.ResolveOutputFormat(
                job.Settings.OutputMode,
                job.OutputFormat,
                detected.Format);

            if (!OutputFormatRules.IsSupportedOutputFormat(outputFormat, _codecCapabilityService.CanEncode(ImageFormat.Heic)))
            {
                return outputFormat == ImageFormat.Heic
                    ? Fail("heic_encoder_unavailable", "HEIC encoder is not available in the packaged native codec.")
                    : Fail("unsupported_output_format", "Unsupported output format.");
            }

            if (outputFormat == ImageFormat.Heif || outputFormat == ImageFormat.Svg)
            {
                return Fail("unsupported_output_format", "HEIF and SVG are not supported output formats.");
            }

            Report(progress, ConversionStatus.Reading, "Reading source image.");
            ImageDimensions sourceDimensions;
            ImageDimensions expectedDimensions;
            var svgWarnings = new List<string>();
            if (detected.Format == ImageFormat.Svg)
            {
                var svgDimensions = _svgInspector.Inspect(job.SourcePath, SvgSecurityPolicy.SafeDefault, cancellationToken);
                var resolvedSvgDimensions = Core.Conversion.SvgDimensionResolver.Resolve(svgDimensions, job.Settings.SvgRasterization, SvgSecurityPolicy.SafeDefault);
                sourceDimensions = new ImageDimensions(resolvedSvgDimensions.Width, resolvedSvgDimensions.Height);
                expectedDimensions = ResizeCalculator.Calculate(sourceDimensions, job.Settings.Resize);
                svgWarnings.AddRange(resolvedSvgDimensions.Warnings);
            }
            else if (detected.Format is ImageFormat.Heic or ImageFormat.Heif)
            {
                sourceDimensions = await Task.Run(() => _heicDecoder.ReadDimensions(job.SourcePath), cancellationToken);
                expectedDimensions = ResizeCalculator.Calculate(sourceDimensions, job.Settings.Resize);
            }
            else
            {
                using var header = await Task.Run(() => Image.NewFromFile(job.SourcePath, access: Enums.Access.Sequential), cancellationToken);
                sourceDimensions = new ImageDimensions(header.Width, header.Height);
                expectedDimensions = ResizeCalculator.Calculate(sourceDimensions, job.Settings.Resize);
            }

            var warnings = new List<string>(svgWarnings);
            var hasAlpha = false;

            tempPath = Path.Combine(Path.GetTempPath(), "ImageConverter", Guid.NewGuid().ToString("N") + outputFormat.GetExtension());
            Directory.CreateDirectory(Path.GetDirectoryName(tempPath)!);

            Report(progress, ConversionStatus.Decoding, "Decoding image.");
            using (var loaded = await Task.Run(() => LoadSource(job.SourcePath, detected.Format, sourceDimensions), cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();

                Report(progress, ConversionStatus.Transforming, "Applying transforms.");
                using var oriented = loaded.Autorot();
                hasAlpha = HasAlphaChannel(oriented);
                job.HasTransparency = hasAlpha;

                if (WillDiscardTransparency(outputFormat, hasAlpha))
                {
                    warnings.Add(CreateTransparencyWarning(outputFormat));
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
            var replacementPolicy = job.Settings.ReplacementPolicy;
            var replacementDecision = ReplacementDecision.NotRequested;
            var replacementMessage = "Replacement was not requested.";
            var replacementPerformed = false;
            string? backupPath = null;
            var finalPath = destinationPath;

            if (replacementPolicy.ReplaceOriginal)
            {
                if (detected.Format == ImageFormat.Svg)
                {
                    replacementDecision = ReplacementDecision.RejectedUnsupportedSource;
                    replacementMessage = SvgReplacementUnsupportedWarning;
                    warnings.Add(SvgReplacementUnsupportedWarning);
                }
                else
                {
                Report(progress, ConversionStatus.EvaluatingReplacement, "Evaluating replacement policy.");
                var sameExtension = string.Equals(Path.GetExtension(job.SourcePath), Path.GetExtension(destinationPath), StringComparison.OrdinalIgnoreCase);
                var evaluation = _replacementPolicyEvaluator.Evaluate(
                    replacementPolicy,
                    new ReplacementEvaluationContext
                    {
                        SourceFormat = detected.Format,
                        SourceSizeBytes = sourceInfo.Length,
                        OutputSizeBytes = outputInfo.Length,
                        OutputVerified = true,
                        WouldLoseTransparency = WillDiscardTransparency(outputFormat, hasAlpha),
                        UnsafePath = !sameExtension || string.Equals(Path.GetFullPath(job.SourcePath), Path.GetFullPath(destinationPath), StringComparison.OrdinalIgnoreCase),
                        IsCancellationRequested = cancellationToken.IsCancellationRequested
                    });

                replacementDecision = evaluation.Decision;
                replacementMessage = CreateReplacementMessage(evaluation.Decision);

                _logger.LogInformation(
                    "Replacement evaluated for {SourcePath}. Policy replace {ReplaceOriginal}, smaller {ReplaceOnlyIfSmaller}, minimum reduction {MinimumReduction}. Source bytes {SourceBytes}, output bytes {OutputBytes}, reduction {Reduction}, decision {Decision}.",
                    job.SourcePath,
                    replacementPolicy.ReplaceOriginal,
                    replacementPolicy.ReplaceOnlyIfSmaller,
                    replacementPolicy.MinimumReductionPercentage,
                    sourceInfo.Length,
                    outputInfo.Length,
                    evaluation.ReductionPercentage,
                    evaluation.Decision);

                if (evaluation.IsAllowed)
                {
                    if (_safeFileReplacementService is null)
                    {
                        replacementDecision = ReplacementDecision.Failed;
                        replacementMessage = "Replacement service is not available.";
                    }
                    else
                    {
                        if (replacementPolicy.CreateBackup)
                        {
                            Report(progress, ConversionStatus.CreatingBackup, "Creating backup.");
                        }

                        Report(progress, ConversionStatus.Replacing, "Replacing original.");
                        var replacementResult = await _safeFileReplacementService.ReplaceAsync(job.SourcePath, destinationPath, replacementPolicy, cancellationToken);
                        replacementDecision = replacementResult.Decision;
                        replacementMessage = replacementResult.ErrorMessage is null
                            ? CreateReplacementMessage(replacementResult.Decision)
                            : $"{replacementResult.Decision}: {replacementResult.ErrorMessage}";
                        replacementPerformed = replacementResult.Success;
                        backupPath = replacementResult.BackupPath;
                        finalPath = replacementResult.FinalPath ?? finalPath;

                        if (replacementResult.Success)
                        {
                            try
                            {
                                if (File.Exists(destinationPath))
                                {
                                    File.Delete(destinationPath);
                                }
                            }
                            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                            {
                                warnings.Add($"Converted output cleanup failed after replacement: {exception.Message}");
                            }
                        }
                    }
                }

                if (!replacementPerformed && replacementDecision != ReplacementDecision.NotRequested)
                {
                    warnings.Add(replacementMessage);
                }
                }
            }

            stopwatch.Stop();

            _logger.LogInformation(
                "Converted {SourcePath} from {SourceFormat} to {OutputFormat}. Preset {Preset}. Source {SourceWidth}x{SourceHeight}, output {OutputWidth}x{OutputHeight}. Source bytes {SourceBytes}, output bytes {OutputBytes}, duration {DurationMs}ms, replacement {ReplacementDecision}, backup {BackupPath}, warnings {Warnings}.",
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
                replacementDecision,
                backupPath,
                string.Join("; ", warnings));

            Report(progress, warnings.Count == 0 ? ConversionStatus.Completed : ConversionStatus.CompletedWithWarning, "Completed.");
            return new ConversionResult
            {
                Success = true,
                OutputPath = finalPath,
                OutputSizeBytes = replacementPerformed ? new FileInfo(finalPath).Length : outputInfo.Length,
                ReductionPercentage = reduction,
                OutputWidth = expectedDimensions.Width,
                OutputHeight = expectedDimensions.Height,
                Warnings = warnings,
                ReplacementRequested = replacementPolicy.ReplaceOriginal,
                ReplacementPerformed = replacementPerformed,
                ReplacementDecision = replacementDecision,
                ReplacementMessage = replacementMessage,
                BackupPath = backupPath,
                OriginalPath = job.SourcePath,
                FinalPath = finalPath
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
        catch (SvgSecurityException exception)
        {
            _logger.LogWarning(exception, "SVG security rejection for {SourcePath}. Category {Category}.", job.SourcePath, exception.ErrorCode);
            return Fail(exception.ErrorCode, exception.Message);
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
        if ((outputFormat != ImageFormat.Jpeg && outputFormat != ImageFormat.Heic) || !hasAlpha)
        {
            return image.Copy();
        }

        return image.Flatten(background: [255.0, 255.0, 255.0]);
    }

    private static bool HasAlphaChannel(Image image) => image.HasAlpha();

    private static bool WillDiscardTransparency(ImageFormat outputFormat, bool hasAlpha) =>
        hasAlpha && outputFormat is ImageFormat.Jpeg or ImageFormat.Heic;

    private static string CreateTransparencyWarning(ImageFormat outputFormat) =>
        outputFormat == ImageFormat.Heic
            ? "Transparency was flattened for HEIC output because alpha support was not confirmed. A white background was applied."
            : TransparencyRemovedWarning;

    private Image LoadSource(string path, ImageFormat sourceFormat, ImageDimensions svgDimensions)
    {
        if (sourceFormat is ImageFormat.Heic or ImageFormat.Heif)
        {
            return _heicDecoder.Decode(path);
        }

        if (sourceFormat != ImageFormat.Svg)
        {
            return Image.NewFromFile(path, access: Enums.Access.Random);
        }

        return Image.NewFromFile(path, access: Enums.Access.Random)
            .ThumbnailImage(svgDimensions.Width, height: svgDimensions.Height, size: Enums.Size.Force);
    }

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
            case ImageFormat.Heic:
                image.Heifsave(path, q: settings.Quality, keep: keep);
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
            ImageFormat.Heic => loader.Contains("heif", StringComparison.OrdinalIgnoreCase) || loader.Contains("heic", StringComparison.OrdinalIgnoreCase),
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

    private static string CreateReplacementMessage(ReplacementDecision decision) => decision switch
    {
        ReplacementDecision.NotRequested => "NotRequested: Replacement was not requested.",
        ReplacementDecision.Allowed => "Allowed: Replacement was allowed.",
        ReplacementDecision.Replaced => "Replaced: Original file was replaced after verification.",
        ReplacementDecision.RejectedOutputNotSmaller => "RejectedOutputNotSmaller: Original replacement skipped because the converted output is not smaller.",
        ReplacementDecision.RejectedMinimumReductionNotReached => "RejectedMinimumReductionNotReached: Original replacement skipped because the minimum reduction was not reached.",
        ReplacementDecision.RejectedUnsupportedSource => "RejectedUnsupportedSource: Original replacement skipped because the source format is not supported for replacement.",
        ReplacementDecision.RejectedRawSource => "RejectedRawSource: Original replacement skipped because RAW sources are never replaced.",
        ReplacementDecision.RejectedAnimationLoss => "RejectedAnimationLoss: Original replacement skipped because animation loss is not allowed.",
        ReplacementDecision.RejectedTransparencyLoss => "RejectedTransparencyLoss: Original replacement skipped because transparency loss is not allowed.",
        ReplacementDecision.RejectedVerificationFailure => "RejectedVerificationFailure: Original replacement skipped because output verification failed.",
        ReplacementDecision.RejectedBackupFailure => "RejectedBackupFailure: Original replacement skipped because backup creation failed.",
        ReplacementDecision.RejectedUnsafePath => "RejectedUnsafePath: Original replacement skipped because the path or format change is unsafe.",
        ReplacementDecision.RejectedCancelled => "RejectedCancelled: Original replacement skipped because cancellation was requested.",
        ReplacementDecision.Failed => "Failed: Original replacement failed.",
        _ => $"{decision}: Original replacement skipped."
    };
}
