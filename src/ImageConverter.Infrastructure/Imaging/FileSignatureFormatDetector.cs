using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Core.Validation;
using System.Text;
using System.Xml;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class FileSignatureFormatDetector : IFileFormatDetector
{
    private const int SvgInspectionBytes = 8192;
    private static readonly HashSet<string> HeicBrands = new(StringComparer.Ordinal)
    {
        "heic", "heix", "hevc", "hevx", "heim", "heis"
    };

    private static readonly HashSet<string> HeifBrands = new(StringComparer.Ordinal)
    {
        "mif1", "msf1"
    };

    private static readonly Dictionary<string, ImageFormat> ExtensionMap = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ImageFormat.Jpeg,
        [".jpeg"] = ImageFormat.Jpeg,
        [".png"] = ImageFormat.Png,
        [".gif"] = ImageFormat.Gif,
        [".webp"] = ImageFormat.WebP,
        [".tif"] = ImageFormat.Tiff,
        [".tiff"] = ImageFormat.Tiff,
        [".heic"] = ImageFormat.Heic,
        [".heif"] = ImageFormat.Heif,
        [".svg"] = ImageFormat.Svg
        ,[".nef"] = ImageFormat.Nef
        ,[".cr2"] = ImageFormat.Cr2
    };

    public async Task<DetectedFileFormat> DetectAsync(string path, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(path);
        ImageFormat? extensionFormat = ExtensionMap.GetValueOrDefault(extension);
        ImageFormat signatureFormat;

        try
        {
            var buffer = new byte[SvgInspectionBytes];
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

        if (bytes.Length >= 6 &&
            bytes[0] == (byte)'G' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'8' &&
            ((bytes[4] == (byte)'7' && bytes[5] == (byte)'a') || (bytes[4] == (byte)'9' && bytes[5] == (byte)'a')))
        {
            return ImageFormat.Gif;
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

        if (bytes.Length >= 12 && IsTiff(bytes) &&
            bytes[8] == (byte)'C' && bytes[9] == (byte)'R' && bytes[10] == 2 && bytes[11] == 0)
        {
            return ImageFormat.Cr2;
        }

        if (bytes.Length >= 4 && IsTiff(bytes) && LooksLikeNikonNef(bytes))
        {
            return ImageFormat.Nef;
        }

        if (bytes.Length >= 4 &&
            ((bytes[0] == 0x49 && bytes[1] == 0x49 && bytes[2] == 0x2A && bytes[3] == 0x00) ||
             (bytes[0] == 0x4D && bytes[1] == 0x4D && bytes[2] == 0x00 && bytes[3] == 0x2A)))
        {
            return ImageFormat.Tiff;
        }

        var heif = DetectHeif(bytes);
        if (heif != ImageFormat.Unknown)
        {
            return heif;
        }

        if (DetectSvg(bytes))
        {
            return ImageFormat.Svg;
        }

        return ImageFormat.Unknown;
    }

    private static bool IsTiff(ReadOnlySpan<byte> bytes) => bytes.Length >= 4 &&
        ((bytes[0] == 0x49 && bytes[1] == 0x49 && bytes[2] == 0x2A && bytes[3] == 0) ||
         (bytes[0] == 0x4D && bytes[1] == 0x4D && bytes[2] == 0 && bytes[3] == 0x2A));

    private static bool LooksLikeNikonNef(ReadOnlySpan<byte> bytes)
    {
        var text = Encoding.ASCII.GetString(bytes);
        return text.Contains("NIKON", StringComparison.OrdinalIgnoreCase) &&
               (text.Contains("NIKON CORPORATION", StringComparison.OrdinalIgnoreCase) || text.Contains("NIKON D", StringComparison.OrdinalIgnoreCase) || text.Contains("NIKON Z", StringComparison.OrdinalIgnoreCase));
    }

    private static ImageFormat DetectHeif(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 16 ||
            bytes[4] != 0x66 ||
            bytes[5] != 0x74 ||
            bytes[6] != 0x79 ||
            bytes[7] != 0x70)
        {
            return ImageFormat.Unknown;
        }

        var boxSize = ReadUInt32BigEndian(bytes[..4]);
        if (boxSize < 16 || boxSize > bytes.Length)
        {
            boxSize = (uint)bytes.Length;
        }

        for (var offset = 8; offset + 4 <= boxSize; offset += 4)
        {
            var brand = Encoding.ASCII.GetString(bytes.Slice(offset, 4));
            if (HeicBrands.Contains(brand))
            {
                return ImageFormat.Heic;
            }

            if (HeifBrands.Contains(brand))
            {
                return ImageFormat.Heif;
            }
        }

        return ImageFormat.Unknown;
    }

    private static uint ReadUInt32BigEndian(ReadOnlySpan<byte> bytes) =>
        ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];

    private static bool DetectSvg(ReadOnlySpan<byte> bytes)
    {
        try
        {
            var text = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
            using var stringReader = new StringReader(text);
            using var reader = XmlReader.Create(stringReader, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true
            });

            while (reader.Read())
            {
                if (reader.NodeType != XmlNodeType.Element)
                {
                    continue;
                }

                return string.Equals(reader.LocalName, "svg", StringComparison.OrdinalIgnoreCase) &&
                       (string.IsNullOrEmpty(reader.NamespaceURI) ||
                        string.Equals(reader.NamespaceURI, "http://www.w3.org/2000/svg", StringComparison.Ordinal));
            }
        }
        catch (XmlException)
        {
        }

        return false;
    }
}
