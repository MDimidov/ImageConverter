using ImageConverter.Core.Conversion;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;
using ImageConverter.Core.Validation;

namespace ImageConverter.Core.Tests;

public sealed class RawSupportTests
{
    [Theory]
    [InlineData(ImageFormat.Nef)]
    [InlineData(ImageFormat.Cr2)]
    public void Raw_formats_are_input_only(ImageFormat format)
    {
        Assert.True(OutputFormatRules.IsSupportedSourceFormat(format));
        Assert.False(OutputFormatRules.IsSupportedOutputFormat(format));
        Assert.Throws<ArgumentOutOfRangeException>(() => format.GetExtension());
    }

    [Theory]
    [InlineData(ImageFormat.Nef)]
    [InlineData(ImageFormat.Cr2)]
    public void Raw_replacement_is_rejected_even_without_raw_hint(ImageFormat format)
    {
        var result = new ReplacementPolicyEvaluator().Evaluate(new ReplacementPolicy { ReplaceOriginal = true }, new ReplacementEvaluationContext
        {
            SourceFormat = format, SourceSizeBytes = 100, OutputSizeBytes = 50, OutputVerified = true
        });
        Assert.Equal(ReplacementDecision.RejectedRawSource, result.Decision);
        Assert.Equal(ReplacementFailureCode.RawSourceRejected, result.FailureCode);
    }

    [Fact]
    public void Preserve_original_mode_resolves_raw_to_raster_selection() =>
        Assert.Equal(ImageFormat.Png, OutputFormatRules.ResolveOutputFormat(OutputMode.PreserveOriginalFormat, ImageFormat.Png, ImageFormat.Nef));

    [Fact]
    public void Raw_settings_sanitize_invalid_and_unsafe_values()
    {
        var settings = new RawDevelopmentSettings { Mode = (RawProcessingMode)999, ExposureCompensationEv = 99, OutputColorSpace = "AdobeRGB" }.Sanitize();
        Assert.Equal(RawProcessingMode.EmbeddedPreview, settings.Mode);
        Assert.Equal(3, settings.ExposureCompensationEv);
        Assert.Equal("sRGB", settings.OutputColorSpace);
        var limits = new RawLimits { MaximumWidth = -1, MaximumConcurrentFullDevelopmentJobs = 99, ExternalProcessTimeoutSeconds = 1 }.Sanitize();
        Assert.Equal(30_000, limits.MaximumWidth);
        Assert.Equal(1, limits.MaximumConcurrentFullDevelopmentJobs);
        Assert.Equal(180, limits.ExternalProcessTimeoutSeconds);
    }

    [Fact]
    public void Raw_limits_report_size_and_dimension_failures()
    {
        var limits = new RawLimits { MaximumInputBytes = 100, MaximumWidth = 100, MaximumHeight = 100, MaximumMegapixels = 0.01 };
        Assert.Equal(RawFailureCode.FileSizeExceedsLimit, limits.Validate(101, 10, 10));
        Assert.Equal(RawFailureCode.DimensionsExceedLimit, limits.Validate(50, 101, 10));
    }
}
