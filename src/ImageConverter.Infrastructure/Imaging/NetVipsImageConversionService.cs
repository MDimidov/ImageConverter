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
    public const string ExportFramesReplacementWarning = "Frame export never replaces the original source.";

    private readonly IFileFormatDetector _fileFormatDetector;
    private readonly IImageCodecCapabilityService _codecCapabilityService;
    private readonly ISafeFileReplacementService? _safeFileReplacementService;
    private readonly ILogger<NetVipsImageConversionService> _logger;
    private readonly OutputPathGenerator _outputPathGenerator = new();
    private readonly ReplacementPolicyEvaluator _replacementPolicyEvaluator = new();
    private readonly SecureSvgInspector _svgInspector = new();
    private readonly MagickHeicDecoder _heicDecoder = new();
    private readonly IRawImageProcessor? _rawProcessor;
    private readonly IRawCapabilityService? _rawCapabilities;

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
        : this(fileFormatDetector, codecCapabilityService, safeFileReplacementService, null, null, logger)
    {
    }

    public NetVipsImageConversionService(
        IFileFormatDetector fileFormatDetector,
        IImageCodecCapabilityService codecCapabilityService,
        ISafeFileReplacementService? safeFileReplacementService,
        IRawImageProcessor? rawProcessor,
        IRawCapabilityService? rawCapabilities,
        ILogger<NetVipsImageConversionService> logger)
    {
        _fileFormatDetector = fileFormatDetector;
        _codecCapabilityService = codecCapabilityService;
        _safeFileReplacementService = safeFileReplacementService;
        _logger = logger;
        _rawProcessor = rawProcessor;
        _rawCapabilities = rawCapabilities;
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
        string? rawRasterPath = null;
        OptimizationResult? optimizationResult = null;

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

            var isRaw = OutputFormatRules.IsRaw(detected.Format);
            if (!isRaw && !_codecCapabilityService.CanDecode(detected.Format))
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

            var targetEnabled = job.Settings.OptimizationMode == OptimizationMode.TargetFileSize && job.Settings.TargetFileSize.Enabled;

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
            var rawWarnings = new List<string>();
            if (isRaw)
            {
                if (_rawProcessor is null || _rawCapabilities?.CanInspect(detected.Format) != true)
                    return Fail("raw_backend_unavailable", _rawCapabilities?.GetCapabilities().FailureReason ?? "RAW backend is unavailable.");
                rawRasterPath = Path.Combine(Path.GetTempPath(), "ImageConverter", "Raw", Guid.NewGuid().ToString("N") + (job.Settings.RawDevelopment.Mode == RawProcessingMode.EmbeddedPreview ? ".jpg" : ".tif"));
                Directory.CreateDirectory(Path.GetDirectoryName(rawRasterPath)!);
                var rawResult = await _rawProcessor.ProcessAsync(job.SourcePath, rawRasterPath, job.Settings.RawDevelopment, job.Settings.RawLimits, progress, cancellationToken);
                if (!rawResult.Success) return Fail($"raw_{rawResult.FailureCode.ToString().ToLowerInvariant()}", rawResult.ErrorMessage ?? "RAW processing failed.");
                using (var rawHeader = Image.NewFromFile(rawRasterPath, access: Enums.Access.Sequential))
                using (var orientedRawHeader = rawHeader.Autorot())
                {
                    sourceDimensions = new ImageDimensions(orientedRawHeader.Width, orientedRawHeader.Height);
                }
                expectedDimensions = ResizeCalculator.Calculate(sourceDimensions, job.Settings.Resize);
                rawWarnings.AddRange(rawResult.Warnings);
                if (job.RawInfo?.FullWidth is > 0 && job.RawInfo.FullHeight is > 0 && rawResult.ActualMode == RawProcessingMode.EmbeddedPreview && (sourceDimensions.Width < job.RawInfo.FullWidth || sourceDimensions.Height < job.RawInfo.FullHeight))
                    rawWarnings.Add($"Embedded preview dimensions {sourceDimensions.Width} x {sourceDimensions.Height} are lower than full RAW dimensions {job.RawInfo.FullWidth} x {job.RawInfo.FullHeight}.");
            }
            else if (detected.Format == ImageFormat.Svg)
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

            var warnings = new List<string>(svgWarnings.Concat(rawWarnings));
            var hasAlpha = false;
            var animation = detected.Format is ImageFormat.Gif or ImageFormat.WebP
                ? await InspectAnimationAsync(job.SourcePath, cancellationToken)
                : new AnimationInfo { Width = sourceDimensions.Width, Height = sourceDimensions.Height };
            job.IsAnimated = animation.IsAnimated;
            job.FrameCount = animation.FrameCount;
            job.FrameDelaysMilliseconds = animation.FrameDelaysMilliseconds;
            job.LoopCount = animation.LoopCount;

            var limits = job.Settings.AnimationLimits.Sanitize();
            if (animation.FrameCount > limits.MaximumFrameCount)
                return Fail("animation_frame_count_exceeds_limit", $"Animation has {animation.FrameCount} frames; the limit is {limits.MaximumFrameCount}.");
            if ((long)animation.Width * animation.Height * animation.FrameCount > limits.MaximumTotalFramePixels)
                return Fail("animation_total_pixels_exceeds_limit", "Animation exceeds the total decoded-pixel safety limit.");

            var animationOutputSupported = outputFormat switch
            {
                ImageFormat.Gif => _codecCapabilityService.GetCapabilities().CanEncodeAnimatedGif,
                ImageFormat.WebP => _codecCapabilityService.GetCapabilities().CanEncodeAnimatedWebP,
                _ => false
            };
            var animationDecision = AnimationPolicyEvaluator.Evaluate(animation.IsAnimated, animation.FrameCount, job.Settings.AnimationPolicy, animationOutputSupported);
            if (!animationDecision.IsAllowed)
                return Fail(animationDecision.RejectionCode ?? "animation_policy_rejected", animationDecision.RejectionReason ?? "Animation policy rejected the conversion.");
            if (animationDecision.Warning is not null) warnings.Add(animationDecision.Warning);
            if (animationDecision.FrameExportRequired)
            {
                if (targetEnabled) return Fail("animated_output_incompatible", "Target-size optimization is not supported for frame export.");
                return await ExportFramesAsync(job, detected.Format, animation, sourceInfo.Length, progress, cancellationToken);
            }

            if (targetEnabled)
            {
                var validation = TargetSizeValidator.Validate(new OptimizationRequest(outputFormat, expectedDimensions, job.Settings.TargetFileSize, animation.IsAnimated, job.Settings.AnimationPolicy, _codecCapabilityService.CanEncode(outputFormat)));
                if (!validation.IsValid) return Fail(validation.FailureCode.ToString().ToLowerInvariant(), validation.Message ?? "Target-size settings are invalid.");
            }

            tempPath = Path.Combine(Path.GetTempPath(), "ImageConverter", Guid.NewGuid().ToString("N") + outputFormat.GetExtension());
            Directory.CreateDirectory(Path.GetDirectoryName(tempPath)!);

            Report(progress, ConversionStatus.Decoding, "Decoding image.");
            using (var loaded = await Task.Run(() => isRaw ? Image.NewFromFile(rawRasterPath!, access: Enums.Access.Random) : LoadSource(job.SourcePath, detected.Format, sourceDimensions, animation.IsAnimated), cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();

                Report(progress, ConversionStatus.Transforming, "Applying transforms.");
                using var orientedAll = loaded.Autorot();
                using var oriented = animationDecision.AnimationLost
                    ? orientedAll.Crop(0, 0, animation.Width, animation.Height)
                    : orientedAll.Copy();
                using var transformed = ApplyTransforms(oriented, job.Settings.Transform);
                var transformedDimensions = new ImageDimensions(transformed.Width, animationDecision.AnimationPreserved ? GetInt(transformed, "page-height", transformed.Height) : transformed.Height);
                expectedDimensions = ResizeCalculator.Calculate(transformedDimensions, job.Settings.Resize);
                hasAlpha = HasAlphaChannel(transformed);
                job.HasTransparency = hasAlpha;

                if (WillDiscardTransparency(outputFormat, hasAlpha))
                {
                    warnings.Add(CreateTransparencyWarning(outputFormat));
                }

                if (targetEnabled)
                {
                    optimizationResult = await OptimizeAsync(transformed, transformedDimensions, expectedDimensions, outputFormat, job.Settings, tempPath, progress, cancellationToken);
                    if (optimizationResult.FailureCode != OptimizationFailureCode.None)
                        return Fail(optimizationResult.FailureCode.ToString().ToLowerInvariant(), "Target-size optimization could not produce an acceptable output.");
                    expectedDimensions = optimizationResult.FinalDimensions;
                    if (!optimizationResult.TargetAchieved) warnings.Add("The requested target size was not achieved; the closest safe result was retained.");
                    if (optimizationResult.DimensionsReduced) warnings.Add("Image dimensions were reduced explicitly as allowed by the target-size settings.");
                }
                else
                {
                    using var resized = ResizeIfNeeded(transformed, transformedDimensions, expectedDimensions);
                    using var watermarked = ApplyWatermark(resized, job.Settings.Watermark);
                    using var encodedImage = FlattenForJpegIfNeeded(watermarked, outputFormat, watermarked.HasAlpha());
                    Report(progress, ConversionStatus.Encoding, "Encoding output.");
                    await Task.Run(() => Save(encodedImage, tempPath, outputFormat, job.Settings), cancellationToken);
                }
            }

            ReleaseNativeHandles();
            Report(progress, ConversionStatus.Verifying, "Verifying output.");
            var verification = await VerifyAsync(tempPath, job.SourcePath, outputFormat, expectedDimensions, cancellationToken,
                animationDecision.AnimationPreserved ? animation.FrameCount : 1);
            ReleaseNativeHandles();
            if (!verification.Success)
            {
                return Fail("verification_failed", verification.ErrorMessage ?? "Output verification failed.");
            }

            var destinationPath = job.Settings.BatchRename.Enabled && !string.IsNullOrWhiteSpace(job.DestinationPath)
                ? Path.GetFullPath(job.DestinationPath)
                : _outputPathGenerator.CreateDestinationPath(job.SourcePath, outputFormat);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            if (string.Equals(Path.GetFullPath(destinationPath), Path.GetFullPath(job.SourcePath), StringComparison.OrdinalIgnoreCase))
            {
                return Fail("invalid_output_path", "Output path would overwrite the source file.");
            }

            File.Move(tempPath, destinationPath);
            tempPath = null;

            var outputInfo = new FileInfo(destinationPath);
            if (targetEnabled && job.Settings.TargetFileSize.Policy == TargetSizePolicy.HardLimit && outputInfo.Length > job.Settings.TargetFileSize.TargetBytes)
            {
                File.Delete(destinationPath);
                return Fail("finalfileexceedshardlimit", "The finalized output exceeds the selected hard limit and was removed.");
            }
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
                var evaluation = _replacementPolicyEvaluator.Evaluate(
                    replacementPolicy,
                    new ReplacementEvaluationContext
                    {
                        SourceFormat = detected.Format,
                        SourceSizeBytes = sourceInfo.Length,
                        OutputSizeBytes = outputInfo.Length,
                        OutputVerified = true,
                        IsRawSource = isRaw,
                        IsAnimatedSource = animation.IsAnimated,
                        WouldLoseAnimation = animationDecision.AnimationLost,
                        AnimationPreserved = animationDecision.AnimationPreserved,
                        WouldLoseTransparency = WillDiscardTransparency(outputFormat, hasAlpha),
                        UnsafePath = string.Equals(Path.GetFullPath(job.SourcePath), Path.GetFullPath(destinationPath), StringComparison.OrdinalIgnoreCase),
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
                AnimationPreserved = animationDecision.AnimationPreserved,
                AnimationDiscarded = animationDecision.AnimationLost,
                SourceFrameCount = animation.FrameCount,
                ReplacementRequested = replacementPolicy.ReplaceOriginal,
                ReplacementPerformed = replacementPerformed,
                ReplacementDecision = replacementDecision,
                ReplacementMessage = replacementMessage,
                BackupPath = backupPath,
                OriginalPath = job.SourcePath,
                FinalPath = finalPath
                ,Optimization = optimizationResult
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
            if (rawRasterPath is not null && File.Exists(rawRasterPath))
            {
                try { File.Delete(rawRasterPath); }
                catch (Exception exception) { _logger.LogWarning(exception, "Failed to delete RAW intermediate {RawRasterPath}.", rawRasterPath); }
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

    private async Task<OptimizationResult> OptimizeAsync(Image prepared, ImageDimensions sourceDimensions, ImageDimensions initialDimensions, ImageFormat format, ConversionSettings conversion, string selectedPath, IProgress<ConversionProgress>? progress, CancellationToken token)
    {
        var started = Stopwatch.StartNew();
        var settings = conversion.TargetFileSize.Sanitize();
        var attempts = new List<OptimizationAttempt>();
        var directory = Path.Combine(Path.GetTempPath(), "ImageConverter", "optimization", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var dimensions = initialDimensions;
        var reduced = false;
        try
        {
            ReportOptimization(progress, OptimizationStage.PreparingImage, 0, settings, null, dimensions, null, null, 0);
            for (var stage = 0; stage <= settings.MaximumDimensionStages && attempts.Count < settings.MaximumTotalAttempts; stage++)
            {
                var low = settings.MinimumQuality;
                var high = settings.MaximumQuality;
                var perDimension = 0;
                while (low <= high && perDimension < settings.MaximumAttempts && attempts.Count < settings.MaximumTotalAttempts)
                {
                    token.ThrowIfCancellationRequested();
                    if (started.Elapsed >= TimeSpan.FromSeconds(settings.TimeoutSeconds))
                        return Result(OptimizationFailureCode.OptimizationTimeout, null);
                    var quality = OptimizationDecisionEngine.NextQuality(low, high);
                    var number = attempts.Count + 1;
                    var path = Path.Combine(directory, $"attempt-{number:D3}{format.GetExtension()}");
                    ReportOptimization(progress, OptimizationStage.EncodingAttempt, number, settings, quality, dimensions, null, OptimizationDecisionEngine.SelectBest(attempts, settings.TargetBytes, settings.Policy)?.Bytes, stage);
                    using (var resized = ResizeIfNeeded(prepared, sourceDimensions, dimensions))
                    using (var watermarked = ApplyWatermark(resized, conversion.Watermark))
                    using (var flattened = FlattenForJpegIfNeeded(watermarked, format, watermarked.HasAlpha()))
                    {
                        var trialSettings = new ConversionSettings { Quality = quality, MetadataPolicy = conversion.MetadataPolicy };
                        await Task.Run(() => Save(flattened, path, format, trialSettings), token);
                    }
                    var bytes = new FileInfo(path).Length;
                    attempts.Add(new OptimizationAttempt(number, stage, quality, dimensions, bytes, path));
                    ReportOptimization(progress, OptimizationStage.MeasuringAttempt, number, settings, quality, dimensions, bytes, OptimizationDecisionEngine.SelectBest(attempts, settings.TargetBytes, settings.Policy)?.Bytes, stage);
                    perDimension++;
                    if (bytes <= settings.TargetBytes) low = quality + 1; else high = quality - 1;
                }

                var compliant = OptimizationDecisionEngine.SelectBest(attempts.Where(a => a.DimensionStage == stage), settings.TargetBytes, TargetSizePolicy.HardLimit);
                if (compliant is not null) break;
                if (!settings.AllowDimensionReduction || stage == settings.MaximumDimensionStages) break;
                var decision = OptimizationDecisionEngine.Reduce(dimensions, settings);
                if (!decision.ShouldReduce) break;
                dimensions = decision.Dimensions; reduced = true;
                ReportOptimization(progress, OptimizationStage.ReducingDimensions, attempts.Count, settings, null, dimensions, null, null, stage + 1);
            }

            var best = OptimizationDecisionEngine.SelectBest(attempts, settings.TargetBytes, settings.Policy);
            if (best is null) return Result(settings.Policy == TargetSizePolicy.HardLimit && attempts.Count > 0 ? OptimizationFailureCode.HardLimitNotAchievable : OptimizationFailureCode.NoValidCandidate, attempts.OrderBy(a => a.Bytes).ThenByDescending(a => a.Quality).FirstOrDefault());
            if (settings.Policy == TargetSizePolicy.HardLimit && best.Bytes > settings.TargetBytes) return Result(OptimizationFailureCode.HardLimitNotAchievable, best);
            ReportOptimization(progress, OptimizationStage.SelectingBestCandidate, attempts.Count, settings, best.Quality, best.Dimensions, best.Bytes, best.Bytes, best.DimensionStage);
            File.Move(best.CandidatePath!, selectedPath);
            return Result(OptimizationFailureCode.None, best);
        }
        finally
        {
            try { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
            catch (Exception ex) { _logger.LogWarning(ex, "Failed to clean optimization directory {Directory}.", directory); }
        }

        OptimizationResult Result(OptimizationFailureCode failure, OptimizationAttempt? best)
        {
            var achieved = best?.Bytes <= settings.TargetBytes;
            var warningCodes = new List<OptimizationWarningCode>();
            if (best is not null && !achieved) warningCodes.Add(OptimizationWarningCode.TargetNotAchieved);
            if (reduced) warningCodes.Add(OptimizationWarningCode.DimensionsReduced);
            return new OptimizationResult { TargetBytes=settings.TargetBytes, FinalBytes=best?.Bytes??0, TargetAchieved=achieved, HardLimitSatisfied=settings.Policy!=TargetSizePolicy.HardLimit||achieved, FinalQuality=best?.Quality, FinalDimensions=best?.Dimensions??initialDimensions, AttemptCount=attempts.Count, DimensionsReduced=reduced, OriginalDimensions=initialDimensions, BestCandidate=best, Attempts=attempts.Select(a=>a with { CandidatePath=null }).ToList(), WarningCodes=warningCodes, FailureCode=failure, Elapsed=started.Elapsed };
        }
    }

    private static void ReportOptimization(IProgress<ConversionProgress>? progress, OptimizationStage stage, int attempt, TargetFileSizeSettings settings, int? quality, ImageDimensions dimensions, long? bytes, long? best, int dimensionStage) =>
        progress?.Report(new ConversionProgress { Status = stage is OptimizationStage.Verifying ? ConversionStatus.Verifying : ConversionStatus.Encoding, Message = $"Optimization: {stage}.", OptimizationStage=stage, AttemptNumber=attempt, MaximumAttempts=settings.MaximumTotalAttempts, TrialQuality=quality, TrialDimensions=dimensions, TrialBytes=bytes, TargetBytes=settings.TargetBytes, BestCandidateBytes=best, DimensionStage=dimensionStage });

    private static Image FlattenForJpegIfNeeded(Image image, ImageFormat outputFormat, bool hasAlpha)
    {
        if ((outputFormat != ImageFormat.Jpeg && outputFormat != ImageFormat.Heic) || !hasAlpha)
        {
            return image.Copy();
        }

        return image.Flatten(background: [255.0, 255.0, 255.0]);
    }

    private static bool HasAlphaChannel(Image image) => image.HasAlpha();

    private static Image ApplyTransforms(Image image, TransformSettings settings)
    {
        var validation = TransformValidator.Validate(settings, new ImageDimensions(image.Width, GetInt(image, "page-height", image.Height)));
        if (!validation.IsValid) throw new InvalidOperationException($"{validation.ErrorCode}: {validation.Message}");
        Image current = image.Copy();
        try
        {
            if (settings.Rotation != RotationMode.None)
            {
                var angle = settings.Rotation switch { RotationMode.Clockwise90 => Enums.Angle.D90, RotationMode.Rotate180 => Enums.Angle.D180, _ => Enums.Angle.D270 };
                var next = current.Rot(angle); current.Dispose(); current = next;
            }
            if (settings.Flip != FlipMode.None)
            {
                var next = current.Flip(settings.Flip == FlipMode.Horizontal ? Enums.Direction.Horizontal : Enums.Direction.Vertical); current.Dispose(); current = next;
            }
            if (settings.CropMode != CropMode.None)
            {
                var c=settings.Crop; var x=(int)Math.Floor(c.X*current.Width);var y=(int)Math.Floor(c.Y*current.Height);var w=Math.Min(current.Width-x,Math.Max(1,(int)Math.Floor(c.Width*current.Width)));var h=Math.Min(current.Height-y,Math.Max(1,(int)Math.Floor(c.Height*current.Height)));
                var next=current.Crop(x,y,w,h);current.Dispose();current=next;
            }
            return current;
        }
        catch { current.Dispose(); throw; }
    }

    private static Image ApplyWatermark(Image image, WatermarkSettings settings)
    {
        var validation=WatermarkValidator.Validate(settings);if(!validation.IsValid)throw new InvalidOperationException($"{validation.ErrorCode}: {validation.Message}");
        if(!settings.Enabled)return image.Copy();
        Image mark;
        if(settings.Type==WatermarkType.Image)
        {
            if(!File.Exists(settings.ImagePath))throw new FileNotFoundException("Watermark file is missing.",settings.ImagePath);
            var ext=Path.GetExtension(settings.ImagePath);if(!ext.Equals(".png",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Only PNG image watermarks are supported.");
            using var loaded=Image.NewFromFile(settings.ImagePath,access:Enums.Access.Sequential);var target=Math.Max(1,(int)Math.Round(image.Width*settings.ImageScalePercentage/100d));mark=loaded.ThumbnailImage(target);
        }
        else
        {
            var escaped=settings.Text.Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;");
            mark=Image.Text(escaped,font:$"{settings.FontFamily} {settings.FontSize.ToString(System.Globalization.CultureInfo.InvariantCulture)}",rgba:true,dpi:96);
        }
        using(mark)
        {
            Image placed=mark;if(Math.Abs(settings.RotationAngle)>.001)placed=mark.Rotate(settings.RotationAngle);
            try
            {
                using var alpha=placed.HasAlpha()?placed.ExtractBand(placed.Bands-1):Image.Black(placed.Width,placed.Height).NewFromImage(255);
                using var scaledAlpha=alpha.Linear([settings.Opacity],[0.0]);
                using var rgb=placed.Bands>=3?placed.ExtractBand(0,n:3):placed.Colourspace(Enums.Interpretation.Srgb);
                using var rgba=rgb.Bandjoin(scaledAlpha);
                var (x,y)=WatermarkCoordinates(image.Width,image.Height,rgba.Width,rgba.Height,settings);
                return image.Composite2(rgba,Enums.BlendMode.Over,x:x,y:y);
            }
            finally { if(!ReferenceEquals(placed,mark))placed.Dispose(); }
        }
    }

    private static (int X,int Y) WatermarkCoordinates(int width,int height,int markWidth,int markHeight,WatermarkSettings s)
    {
        var left=s.MarginX;var centerX=(width-markWidth)/2;var right=Math.Max(0,width-markWidth-s.MarginX);var top=s.MarginY;var centerY=(height-markHeight)/2;var bottom=Math.Max(0,height-markHeight-s.MarginY);
        return s.Position switch {WatermarkPosition.TopLeft=>(left,top),WatermarkPosition.TopCenter=>(centerX,top),WatermarkPosition.TopRight=>(right,top),WatermarkPosition.CenterLeft=>(left,centerY),WatermarkPosition.Center=>(centerX,centerY),WatermarkPosition.CenterRight=>(right,centerY),WatermarkPosition.BottomLeft=>(left,bottom),WatermarkPosition.BottomCenter=>(centerX,bottom),WatermarkPosition.Custom=>((int)(s.CustomX*Math.Max(0,width-markWidth)),(int)(s.CustomY*Math.Max(0,height-markHeight))),_=>(right,bottom)};
    }

    private static bool WillDiscardTransparency(ImageFormat outputFormat, bool hasAlpha) =>
        hasAlpha && outputFormat is ImageFormat.Jpeg or ImageFormat.Heic;

    private static string CreateTransparencyWarning(ImageFormat outputFormat) =>
        outputFormat == ImageFormat.Heic
            ? "Transparency was flattened for HEIC output because alpha support was not confirmed. A white background was applied."
            : TransparencyRemovedWarning;

    private Image LoadSource(string path, ImageFormat sourceFormat, ImageDimensions svgDimensions, bool loadAllPages = false)
    {
        if (sourceFormat is ImageFormat.Heic or ImageFormat.Heif)
        {
            return _heicDecoder.Decode(path);
        }

        if (sourceFormat != ImageFormat.Svg)
        {
            return Image.NewFromFile(path, access: Enums.Access.Random, kwargs: loadAllPages ? new VOption { ["n"] = -1 } : null);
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
                image.Webpsave(path, q: settings.Quality, keep: keep, lossless: false,
                    pageHeight: GetInt(image, "page-height", image.Height));
                break;
            case ImageFormat.Tiff:
                image.Tiffsave(path, compression: Enums.ForeignTiffCompression.Deflate, keep: keep);
                break;
            case ImageFormat.Heic:
                image.Heifsave(path, q: settings.Quality, keep: keep);
                break;
            case ImageFormat.Gif:
                image.Gifsave(path, keep: keep);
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
        CancellationToken cancellationToken,
        int expectedFrameCount = 1)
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

        var verifiedHeight = GetInt(output, "page-height", output.Height);
        if (output.Width != expectedDimensions.Width || verifiedHeight != expectedDimensions.Height)
        {
            return (false, "Output dimensions do not match expected resize result.");
        }

        var actualFrameCount = GetInt(output, "n-pages", 1);
        if (actualFrameCount != expectedFrameCount)
        {
            return (false, $"Output frame count {actualFrameCount} does not match expected {expectedFrameCount}.");
        }

        var loader = output.Get("vips-loader")?.ToString() ?? string.Empty;
        var matches = expectedFormat switch
        {
            ImageFormat.Jpeg => loader.Contains("jpeg", StringComparison.OrdinalIgnoreCase),
            ImageFormat.Png => loader.Contains("png", StringComparison.OrdinalIgnoreCase),
            ImageFormat.WebP => loader.Contains("webp", StringComparison.OrdinalIgnoreCase),
            ImageFormat.Tiff => loader.Contains("tiff", StringComparison.OrdinalIgnoreCase),
            ImageFormat.Heic => loader.Contains("heif", StringComparison.OrdinalIgnoreCase) || loader.Contains("heic", StringComparison.OrdinalIgnoreCase),
            ImageFormat.Gif => loader.Contains("gif", StringComparison.OrdinalIgnoreCase),
            _ => false
        };

        return matches ? (true, null) : (false, $"Output format verification failed. Loader was '{loader}'.");
    }

    private static void Report(IProgress<ConversionProgress>? progress, ConversionStatus status, string message) =>
        progress?.Report(new ConversionProgress { Status = status, Message = message });

    private static void Report(IProgress<ConversionProgress>? progress, ConversionStatus status, string message, int currentFrame, int totalFrames) =>
        progress?.Report(new ConversionProgress { Status = status, Message = message, CurrentFrame = currentFrame, TotalFrames = totalFrames });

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

    private static async Task<AnimationInfo> InspectAnimationAsync(string path, CancellationToken cancellationToken)
    {
        using var image = await Task.Run(() => Image.NewFromFile(path, access: Enums.Access.Sequential, kwargs: new VOption { ["n"] = -1 }), cancellationToken);
        var pages = GetInt(image, "n-pages", 1);
        var pageHeight = GetInt(image, "page-height", pages > 1 ? image.Height / pages : image.Height);
        var delays = GetIntArray(image, "delay");
        return new AnimationInfo { IsAnimated = pages > 1, FrameCount = pages, Width = image.Width, Height = pageHeight, LoopCount = GetInt(image, "loop", 0), FrameDelaysMilliseconds = delays, HasAlpha = image.HasAlpha() };
    }

    private async Task<ConversionResult> ExportFramesAsync(ConversionJob job, ImageFormat sourceFormat, AnimationInfo animation, long sourceBytes, IProgress<ConversionProgress>? progress, CancellationToken token)
    {
        var format = job.Settings.FrameExportFormat;
        if (format is ImageFormat.Gif or ImageFormat.Unknown or ImageFormat.Svg or ImageFormat.Heif || !OutputFormatRules.IsSupportedOutputFormat(format, _codecCapabilityService.CanEncode(ImageFormat.Heic)))
            return Fail("unsupported_frame_export_format", "The selected frame export format is not supported.");

        var sourceDirectory = Path.GetDirectoryName(job.SourcePath)!;
        var convertedDirectory = Path.Combine(sourceDirectory, "Converted");
        Directory.CreateDirectory(convertedDirectory);
        var baseDirectory = Path.Combine(convertedDirectory, Path.GetFileNameWithoutExtension(job.SourcePath) + "_converted_frames");
        var finalDirectory = baseDirectory;
        for (var suffix = 1; Directory.Exists(finalDirectory); suffix++) finalDirectory = baseDirectory + "_" + suffix;
        var stagingDirectory = finalDirectory + ".tmp-" + Guid.NewGuid().ToString("N");
        var outputs = new List<string>();
        try
        {
            Directory.CreateDirectory(stagingDirectory);
            using var pages = await Task.Run(() => LoadSource(job.SourcePath, sourceFormat, new ImageDimensions(animation.Width, animation.Height), true), token);
            for (var index = 0; index < animation.FrameCount; index++)
            {
                token.ThrowIfCancellationRequested();
                Report(progress, ConversionStatus.Encoding, $"Encoding frame {index + 1} of {animation.FrameCount}.", index + 1, animation.FrameCount);
                using var frame = pages.Crop(0, index * animation.Height, animation.Width, animation.Height);
                using var transformed = ApplyTransforms(frame, job.Settings.Transform);
                var transformedDimensions = new ImageDimensions(transformed.Width, transformed.Height);
                var expected = ResizeCalculator.Calculate(transformedDimensions, job.Settings.Resize);
                using var resized = ResizeIfNeeded(transformed, transformedDimensions, expected);
                var hasAlpha = resized.HasAlpha();
                using var watermarked = ApplyWatermark(resized, job.Settings.Watermark);
                using var encoded = FlattenForJpegIfNeeded(watermarked, format, hasAlpha);
                var name = FramePathGenerator.CreateFrameFileName(job.SourcePath, index + 1, animation.FrameCount, format);
                var staged = Path.Combine(stagingDirectory, name);
                await Task.Run(() => Save(encoded, staged, format, job.Settings), token);
                var verification = await VerifyAsync(staged, job.SourcePath, format, expected, token);
                if (!verification.Success) return Fail("frame_verification_failure", $"Frame {index + 1} failed verification: {verification.ErrorMessage}");
            }
            Directory.Move(stagingDirectory, finalDirectory);
            outputs.AddRange(Enumerable.Range(1, animation.FrameCount).Select(i => Path.Combine(finalDirectory, FramePathGenerator.CreateFrameFileName(job.SourcePath, i, animation.FrameCount, format))));
            return new ConversionResult { Success = true, AnimationDiscarded = true, SourceFrameCount = animation.FrameCount, ExportedFramePaths = outputs, FrameExportDirectory = finalDirectory, Warnings = job.Settings.ReplacementPolicy.ReplaceOriginal ? [ExportFramesReplacementWarning] : [] };
        }
        finally
        {
            if (Directory.Exists(stagingDirectory)) Directory.Delete(stagingDirectory, true);
        }
    }

    private static int GetInt(Image image, string name, int fallback)
    {
        try { return image.GetTypeOf(name) != 0 ? Convert.ToInt32(image.Get(name)) : fallback; } catch { return fallback; }
    }

    private static IReadOnlyList<int> GetIntArray(Image image, string name)
    {
        try { return image.Get(name) is int[] values ? values : []; } catch { return []; }
    }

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
