using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Core.Validation;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class FileSignatureFormatDetector : IFileFormatDetector
{
    private static readonly Dictionary<string, ImageFormat> ExtensionMap = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ImageFormat.Jpeg,
        [".jpeg"] = ImageFormat.Jpeg,
        [".png"] = ImageFormat.Png,
        [".webp"] = ImageFormat.WebP,
        [".tif"] = ImageFormat.Tiff,
        [".tiff"] = ImageFormat.Tiff,
        [".gif"] = ImageFormat.Gif
    };

    public async Task<DetectedFileFormat> DetectAsync(string path, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(path);
        ImageFormat? extensionFormat = ExtensionMap.GetValueOrDefault(extension);
        ImageFormat signatureFormat;

        try
        {
            var buffer = new byte[16];
            await using var stream = File.OpenRead(path);
            var bytesRead = await stream.ReadAsync(buffer, cancellationToken);
            signatureFormat = DetectFromSignature(buffer.AsSpan(0, bytesRead));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new DetectedFileFormat
            {
                Format = ImageFormat.Unknown,
                Extension = extension,
                IsSupported = false,
                Warning = exception.Message
            };
        }

        var format = signatureFormat != ImageFormat.Unknown ? signatureFormat : extensionFormat ?? ImageFormat.Unknown;
        var warning = signatureFormat != ImageFormat.Unknown &&
                      extensionFormat is not null &&
                      extensionFormat != signatureFormat
            ? $"Extension does not match detected file signature ({signatureFormat})."
            : signatureFormat == ImageFormat.Unknown
                ? "Unsupported or unrecognized file signature."
                : null;

        return new DetectedFileFormat
        {
            Format = format,
            Extension = extension,
            IsSupported = OutputFormatRules.IsSupportedSourceFormat(format),
            Warning = warning
        };
    }

    private static ImageFormat DetectFromSignature(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 &&
            bytes[0] == 0xFF &&
            bytes[1] == 0xD8 &&
            bytes[2] == 0xFF)
        {
            return ImageFormat.Jpeg;
        }

        if (bytes.Length >= 8 &&
            bytes[0] == 0x89 &&
            bytes[1] == 0x50 &&
            bytes[2] == 0x4E &&
            bytes[3] == 0x47 &&
            bytes[4] == 0x0D &&
            bytes[5] == 0x0A &&
            bytes[6] == 0x1A &&
            bytes[7] == 0x0A)
        {
            return ImageFormat.Png;
        }

        if (bytes.Length >= 12 &&
            bytes[0] == 0x52 &&
            bytes[1] == 0x49 &&
            bytes[2] == 0x46 &&
            bytes[3] == 0x46 &&
            bytes[8] == 0x57 &&
            bytes[9] == 0x45 &&
            bytes[10] == 0x42 &&
            bytes[11] == 0x50)
        {
            return ImageFormat.WebP;
        }

        if (bytes.Length >= 4 &&
            ((bytes[0] == 0x49 && bytes[1] == 0x49 && bytes[2] == 0x2A && bytes[3] == 0x00) ||
             (bytes[0] == 0x4D && bytes[1] == 0x4D && bytes[2] == 0x00 && bytes[3] == 0x2A)))
        {
            return ImageFormat.Tiff;
        }

        if (bytes.Length >= 6 &&
            bytes[0] == 0x47 &&
            bytes[1] == 0x49 &&
            bytes[2] == 0x46 &&
            bytes[3] == 0x38 &&
            (bytes[4] == 0x37 || bytes[4] == 0x39) &&
            bytes[5] == 0x61)
        {
            return ImageFormat.Gif;
        }

        return ImageFormat.Unknown;
    }
}
