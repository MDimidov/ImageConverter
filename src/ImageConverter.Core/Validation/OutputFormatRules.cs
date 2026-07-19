using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Validation;

public static class OutputFormatRules
{
    public static bool IsSupportedSourceFormat(ImageFormat format) =>
        format is ImageFormat.Jpeg or ImageFormat.Png or ImageFormat.WebP or ImageFormat.Tiff or ImageFormat.Gif or ImageFormat.Heic or ImageFormat.Heif or ImageFormat.Svg or ImageFormat.Nef or ImageFormat.Cr2;

    public static bool IsSupportedOutputFormat(ImageFormat format) =>
        format is ImageFormat.Jpeg or ImageFormat.Png or ImageFormat.WebP or ImageFormat.Tiff or ImageFormat.Gif;

    public static bool IsSupportedOutputFormat(ImageFormat format, bool heicEncodingAvailable) =>
        IsSupportedOutputFormat(format) || (format == ImageFormat.Heic && heicEncodingAvailable);

    public static ImageFormat ResolveUnsupportedOutputFormat(ImageFormat format, bool heicEncodingAvailable, ImageFormat fallback = ImageFormat.Jpeg) =>
        IsSupportedOutputFormat(format, heicEncodingAvailable) ? format : fallback;

    public static ImageFormat ResolveOutputFormat(OutputMode outputMode, ImageFormat selectedFormat, ImageFormat sourceFormat) =>
        outputMode == OutputMode.PreserveOriginalFormat && !IsRaw(sourceFormat) ? sourceFormat : selectedFormat;

    public static ImageFormat ResolveOutputFormat(
        OutputMode outputMode,
        ImageFormat selectedFormat,
        ImageFormat sourceFormat,
        bool heicEncodingAvailable)
    {
        var resolved = ResolveOutputFormat(outputMode, selectedFormat, sourceFormat);
        return IsSupportedOutputFormat(resolved, heicEncodingAvailable) ? resolved : ImageFormat.Jpeg;
    }

    public static bool IsRaw(ImageFormat format) => format is ImageFormat.Nef or ImageFormat.Cr2;
}
