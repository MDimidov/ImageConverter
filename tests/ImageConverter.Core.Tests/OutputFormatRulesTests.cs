using ImageConverter.Core.Enums;
using ImageConverter.Core.Validation;

namespace ImageConverter.Core.Tests;

public sealed class OutputFormatRulesTests
{
    [Fact]
    public void Supported_formats_are_recognized()
    {
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Jpeg));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Png));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.WebP));
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Tiff));
        Assert.False(OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Gif));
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
}
