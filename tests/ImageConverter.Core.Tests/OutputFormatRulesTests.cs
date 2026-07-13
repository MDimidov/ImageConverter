using FluentAssertions;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Validation;

namespace ImageConverter.Core.Tests;

public sealed class OutputFormatRulesTests
{
    [Fact]
    public void Supported_formats_are_recognized()
    {
        OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Jpeg).Should().BeTrue();
        OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Png).Should().BeTrue();
        OutputFormatRules.IsSupportedSourceFormat(ImageFormat.WebP).Should().BeTrue();
        OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Tiff).Should().BeTrue();
        OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Gif).Should().BeTrue();
        OutputFormatRules.IsSupportedSourceFormat(ImageFormat.Unknown).Should().BeFalse();
    }

    [Fact]
    public void Preserve_original_mode_uses_source_format()
    {
        var resolved = OutputFormatRules.ResolveOutputFormat(
            OutputMode.PreserveOriginalFormat,
            ImageFormat.WebP,
            ImageFormat.Png);

        resolved.Should().Be(ImageFormat.Png);
    }

    [Fact]
    public void Other_modes_use_selected_format()
    {
        var resolved = OutputFormatRules.ResolveOutputFormat(
            OutputMode.OneFormatForAll,
            ImageFormat.WebP,
            ImageFormat.Png);

        resolved.Should().Be(ImageFormat.WebP);
    }
}
