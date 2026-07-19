using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using NetVips;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class NetVipsImageInspector : IImageInspector
{
    private readonly IFileFormatDetector _fileFormatDetector;
    private readonly IImageCodecCapabilityService _codecCapabilityService;
    private readonly SecureSvgInspector _svgInspector = new();
    private readonly MagickHeicDecoder _heicDecoder = new();
    private readonly IRawImageInspector? _rawInspector;
    private readonly IRawCapabilityService? _rawCapabilities;

    public NetVipsImageInspector(IFileFormatDetector fileFormatDetector, IImageCodecCapabilityService codecCapabilityService)
        : this(fileFormatDetector, codecCapabilityService, null, null)
    {
    }

    public NetVipsImageInspector(IFileFormatDetector fileFormatDetector, IImageCodecCapabilityService codecCapabilityService, IRawImageInspector? rawInspector, IRawCapabilityService? rawCapabilities)
    {
        _fileFormatDetector = fileFormatDetector;
        _codecCapabilityService = codecCapabilityService;
        _rawInspector = rawInspector;
        _rawCapabilities = rawCapabilities;
    }

    public async Task<BasicImageInfo> InspectAsync(string path, CancellationToken cancellationToken)
    {
        var formatResult = await _fileFormatDetector.DetectAsync(path, cancellationToken);
        var fileInfo = new FileInfo(path);

        if (!formatResult.IsSupported)
        {
            return new BasicImageInfo
            {
                Path = path,
                FileName = fileInfo.Name,
                Format = formatResult.Format,
                FileSizeBytes = fileInfo.Exists ? fileInfo.Length : 0,
                IsSupported = false,
                WarningOrError = formatResult.Warning ?? "Unsupported file format."
            };
        }

        if (Core.Validation.OutputFormatRules.IsRaw(formatResult.Format))
        {
            try
            {
                if (_rawInspector is null || _rawCapabilities?.CanInspect(formatResult.Format) != true)
                    throw new RawBackendException(RawFailureCode.BackendUnavailable, _rawCapabilities?.GetCapabilities().FailureReason ?? "RAW backend is unavailable.");
                var raw = await _rawInspector.InspectAsync(path, cancellationToken);
                var warning = raw.HasEmbeddedPreview && raw.FullWidth is > 0 && raw.FullHeight is > 0 && raw.PreviewWidth is > 0 && raw.PreviewHeight is > 0 &&
                              (raw.PreviewWidth < raw.FullWidth || raw.PreviewHeight < raw.FullHeight)
                    ? $"Embedded preview is {raw.PreviewWidth} x {raw.PreviewHeight}, lower than full RAW {raw.FullWidth} x {raw.FullHeight}."
                    : formatResult.Warning;
                return new BasicImageInfo { Path = path, FileName = fileInfo.Name, Format = raw.RawFormat, FileSizeBytes = fileInfo.Length, Width = raw.FullWidth, Height = raw.FullHeight, IsSupported = true, RawInfo = raw, WarningOrError = warning };
            }
            catch (Exception exception)
            {
                return new BasicImageInfo { Path = path, FileName = fileInfo.Name, Format = formatResult.Format, FileSizeBytes = fileInfo.Exists ? fileInfo.Length : 0, IsSupported = true, RawInfo = new RawImageInfo { IsRaw = true, RawFormat = formatResult.Format }, WarningOrError = exception.Message };
            }
        }

        if (!_codecCapabilityService.CanDecode(formatResult.Format))
        {
            return new BasicImageInfo
            {
                Path = path,
                FileName = fileInfo.Name,
                Format = formatResult.Format,
                FileSizeBytes = fileInfo.Exists ? fileInfo.Length : 0,
                IsSupported = false,
                WarningOrError = formatResult.Format switch
                {
                    ImageFormat.Heic or ImageFormat.Heif => "HEIC/HEIF decoder is not available in the packaged native codec.",
                    ImageFormat.Svg => "SVG rasterization is not available in the packaged native codec.",
                    _ => "Decoder is not available for this format."
                }
            };
        }

        try
        {
            if (formatResult.Format == ImageFormat.Svg)
            {
                var dimensions = _svgInspector.Inspect(path, SvgSecurityPolicy.SafeDefault, cancellationToken);
                var resolved = Core.Conversion.SvgDimensionResolver.Resolve(dimensions, new SvgRasterizationSettings(), SvgSecurityPolicy.SafeDefault);
                return new BasicImageInfo
                {
                    Path = path,
                    FileName = fileInfo.Name,
                    Format = formatResult.Format,
                    FileSizeBytes = fileInfo.Length,
                    Width = resolved.Width,
                    Height = resolved.Height,
                    IsSupported = true,
                    WarningOrError = JoinWarnings(
                        IsUnsupportedSignatureWarning(formatResult.Warning) ? null : formatResult.Warning,
                        resolved.Warnings)
                };
            }

            if (formatResult.Format is ImageFormat.Heic or ImageFormat.Heif)
            {
                var dimensions = await Task.Run(() => _heicDecoder.ReadDimensions(path), cancellationToken);
                return new BasicImageInfo
                {
                    Path = path,
                    FileName = fileInfo.Name,
                    Format = formatResult.Format,
                    FileSizeBytes = fileInfo.Length,
                    Width = dimensions.Width,
                    Height = dimensions.Height,
                    IsSupported = true,
                    WarningOrError = formatResult.Warning
                };
            }

            using var image = await Task.Run(
                () => formatResult.Format is ImageFormat.Gif or ImageFormat.WebP
                    ? Image.NewFromFile(path, access: Enums.Access.Sequential, kwargs: new VOption { ["n"] = -1 })
                    : Image.NewFromFile(path, access: Enums.Access.Sequential),
                cancellationToken);
            var animation = ReadAnimationInfo(image);
            return new BasicImageInfo
            {
                Path = path,
                FileName = fileInfo.Name,
                Format = formatResult.Format,
                FileSizeBytes = fileInfo.Length,
                Width = animation.Width,
                Height = animation.Height,
                IsSupported = true,
                Animation = animation,
                HasTransparency = image.HasAlpha(),
                WarningOrError = formatResult.Warning
            };
        }
        catch (Exception exception)
        {
            return new BasicImageInfo
            {
                Path = path,
                FileName = fileInfo.Name,
                Format = formatResult.Format == ImageFormat.Unknown ? ImageFormat.Unknown : formatResult.Format,
                FileSizeBytes = fileInfo.Exists ? fileInfo.Length : 0,
                IsSupported = false,
                WarningOrError = exception.Message
            };
        }
    }

    private static AnimationInfo ReadAnimationInfo(Image image)
    {
        var pages = GetInt(image, "n-pages", 1);
        var pageHeight = GetInt(image, "page-height", pages > 1 ? image.Height / pages : image.Height);
        var delays = GetIntArray(image, "delay");
        return new AnimationInfo
        {
            IsAnimated = pages > 1,
            FrameCount = Math.Max(1, pages),
            FrameDelaysMilliseconds = delays,
            LoopCount = GetInt(image, "loop", 0),
            Width = image.Width,
            Height = Math.Max(1, pageHeight),
            HasAlpha = image.HasAlpha()
        };
    }

    private static int GetInt(Image image, string name, int fallback)
    {
        try { return image.GetTypeOf(name) != 0 ? Convert.ToInt32(image.Get(name)) : fallback; }
        catch { return fallback; }
    }

    private static IReadOnlyList<int> GetIntArray(Image image, string name)
    {
        try
        {
            if (image.GetTypeOf(name) == 0) return [];
            return image.Get(name) switch
            {
                int[] values => values,
                object[] values => values.Select(Convert.ToInt32).ToArray(),
                _ => []
            };
        }
        catch { return []; }
    }

    private static bool IsUnsupportedSignatureWarning(string? warning) =>
        string.Equals(warning, "Unsupported or unrecognized file signature.", StringComparison.Ordinal);

    private static string? JoinWarnings(string? detectorWarning, IReadOnlyList<string> inspectionWarnings)
    {
        var warnings = new[] { detectorWarning }
            .Concat(inspectionWarnings)
            .Where(warning => !string.IsNullOrWhiteSpace(warning))
            .ToArray();
        return warnings.Length == 0 ? null : string.Join("; ", warnings);
    }
}
