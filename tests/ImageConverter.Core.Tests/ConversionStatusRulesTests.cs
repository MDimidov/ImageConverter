using ImageConverter.Core.Conversion;
using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Tests;

public sealed class ConversionStatusRulesTests
{
    [Theory]
    [InlineData(ConversionStatus.Completed, ConversionStatus.Reading)]
    [InlineData(ConversionStatus.Failed, ConversionStatus.Encoding)]
    [InlineData(ConversionStatus.Cancelled, ConversionStatus.Verifying)]
    public void Late_progress_cannot_regress_terminal_status(ConversionStatus current, ConversionStatus incoming) =>
        Assert.False(ConversionStatusRules.ShouldApplyProgress(current, incoming));

    [Fact]
    public void Normal_progress_transition_is_allowed() =>
        Assert.True(ConversionStatusRules.ShouldApplyProgress(ConversionStatus.Reading, ConversionStatus.Encoding));
}
