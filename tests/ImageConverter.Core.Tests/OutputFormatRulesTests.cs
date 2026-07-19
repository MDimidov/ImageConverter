using ImageConverter.Core.Enums;
using ImageConverter.Core.Validation;

namespace ImageConverter.Core.Tests;

public sealed class OutputFormatRulesTests
{
    [Fact]
    public void App_defaults_to_webp_while_standalone_conversion_model_remains_jpeg_safe_default()
    {
        Assert.Equal(ImageFormat.Jpeg, new ImageConverter.Core.Models.ConversionSettings().OutputFormat);
        Assert.Equal(ImageFormat.WebP, ImageConverter.Core.Models.AppSettings.Default.Conversion.DefaultOutputFormat);
    }

    [Fact]
    public void Supported_formats_are_recognized()
    {
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Jpeg));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Png));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.WebP));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Tiff));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Heic));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Heif));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Svg));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Gif));
        Assert.False(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Unknown));
    }

    [Fact]
    public void Preserve_original_mode_uses_source_format()
    {
        var resolved = OutputFormatRules.ResolveOutputFormat(
            OutputMode.PreserveOriginalFormat,
            ImageFormat.WebP,
            ImageFormat.Png);

        Assert.Equal(ImageFormat.Png, resolved);
    }

    [Fact]
    public void Other_modes_use_selected_format()
    {
        var resolved = OutputFormatRules.ResolveOutputFormat(
            OutputMode.OneFormatForAll,
            ImageFormat.WebP,
            ImageFormat.Png);

        Assert.Equal(ImageFormat.WebP, resolved);
    }

    [Fact]
    public void Heic_output_requires_encoder_capability()
    {
        Assert.False(OutputFormatRules.IsSupportedOutputFormat(ImageFormat.Heic, heicEncodingAvailable: false));
        Assert.True(OutputFormatRules.IsSupportedOutputFormat(ImageFormat.Heic, heicEncodingAvailable: true));
        Assert.False(OutputFormatRules.IsSupportedOutputFormat(ImageFormat.Svg, heicEncodingAvailable: true));
        Assert.False(OutputFormatRules.IsSupportedOutputFormat(ImageFormat.Heif, heicEncodingAvailable: true));
    }

    [Fact]
    public void Unsupported_persisted_output_recovers_to_webp()
    {
        Assert.Equal(ImageFormat.Jpeg, OutputFormatRules.ResolveUnsupportedOutputFormat(ImageFormat.Heic, heicEncodingAvailable: false));
        Assert.Equal(ImageFormat.Heic, OutputFormatRules.ResolveUnsupportedOutputFormat(ImageFormat.Heic, heicEncodingAvailable: true));
    }
}
