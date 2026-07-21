using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Conversion;

public static class ConversionStatusRules
{
    public static bool ShouldApplyProgress(ConversionStatus current, ConversionStatus incoming) =>
        !BatchStatistics.IsTerminal(current) || BatchStatistics.IsTerminal(incoming);
}
