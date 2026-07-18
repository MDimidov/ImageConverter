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

    public NetVipsImageInspector(IFileFormatDetector fileFormatDetector, IImageCodecCapabilityService codecCapabilityService)
    {
        _fileFormatDetector = fileFormatDetector;
        _codecCapabilityService = codecCapabilityService;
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
                    WarningOrError = string.Join("; ", new[] { formatResult.Warning }.Concat(resolved.Warnings).Where(warning => !string.IsNullOrWhiteSpace(warning)))
                };
            }

            using var image = await Task.Run(() => Image.NewFromFile(path, access: Enums.Access.Sequential), cancellationToken);
            return new BasicImageInfo
            {
                Path = path,
                FileName = fileInfo.Name,
                Format = formatResult.Format,
                FileSizeBytes = fileInfo.Length,
                Width = image.Width,
                Height = image.Height,
                IsSupported = true,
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
}
