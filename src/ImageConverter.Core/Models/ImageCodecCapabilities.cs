using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ImageCodecCapabilities
{
    public bool CanDecodeJpeg { get; init; } = true;
    public bool CanEncodeJpeg { get; init; } = true;
    public bool CanDecodePng { get; init; } = true;
    public bool CanEncodePng { get; init; } = true;
    public bool CanDecodeWebP { get; init; } = true;
    public bool CanEncodeWebP { get; init; } = true;
    public bool CanDecodeTiff { get; init; } = true;
    public bool CanEncodeTiff { get; init; } = true;
    public bool CanDecodeHeic { get; init; }
    public bool CanEncodeHeic { get; init; }
    public bool CanRasterizeSvg { get; init; }
    public bool CanDecodeAnimatedGif { get; init; }
    public bool CanEncodeAnimatedGif { get; init; }
    public bool CanDecodeAnimatedWebP { get; init; }
    public bool CanEncodeAnimatedWebP { get; init; }
    public string LibVipsVersion { get; init; } = "Unknown";
    public string? NativeLibraryPath { get; init; }
    public bool HeifLoaderOperationAvailable { get; init; }
    public bool HeifSaverOperationAvailable { get; init; }
    public string HeicDecoder { get; init; } = "Unavailable";
    public string HeicEncoder { get; init; } = "Unavailable";
    public IReadOnlyList<string> Diagnostics { get; init; } = [];

    public bool CanDecode(ImageFormat format) => format switch
    {
        ImageFormat.Jpeg => CanDecodeJpeg,
        ImageFormat.Png => CanDecodePng,
        ImageFormat.WebP => CanDecodeWebP,
        ImageFormat.Tiff => CanDecodeTiff,
        ImageFormat.Heic or ImageFormat.Heif => CanDecodeHeic,
        ImageFormat.Svg => CanRasterizeSvg,
        ImageFormat.Gif => CanDecodeAnimatedGif,
        _ => false
    };

    public bool CanEncode(ImageFormat format) => format switch
    {
        ImageFormat.Jpeg => CanEncodeJpeg,
        ImageFormat.Png => CanEncodePng,
        ImageFormat.WebP => CanEncodeWebP,
        ImageFormat.Tiff => CanEncodeTiff,
        ImageFormat.Heic => CanEncodeHeic,
        ImageFormat.Gif => CanEncodeAnimatedGif,
        _ => false
    };
}
