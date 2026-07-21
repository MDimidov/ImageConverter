using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Conversion;

public static class OutputFormatExtensions
{
    public static string GetExtension(this ImageFormat format) => format switch
    {
        ImageFormat.Jpeg => ".jpg",
        ImageFormat.Png => ".png",
        ImageFormat.WebP => ".webp",
        ImageFormat.Tiff => ".tif",
        ImageFormat.Heic => ".heic",
        ImageFormat.Gif => ".gif",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported output format.")
    };
}
