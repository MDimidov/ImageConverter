using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Validation;

public static class OutputFormatRules
{
    public static bool IsSupportedSourceFormat(ImageFormat format) =>
        format is ImageFormat.Jpeg or ImageFormat.Png or ImageFormat.WebP or ImageFormat.Tiff;

    public static bool IsSupportedOutputFormat(ImageFormat format) =>
        format is ImageFormat.Jpeg or ImageFormat.Png or ImageFormat.WebP or ImageFormat.Tiff;

    public static ImageFormat ResolveOutputFormat(OutputMode outputMode, ImageFormat selectedFormat, ImageFormat sourceFormat) =>
        outputMode == OutputMode.PreserveOriginalFormat ? sourceFormat : selectedFormat;
}
