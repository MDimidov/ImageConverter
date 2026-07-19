using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Presets;

public static class DefaultPresets
{
    public static IReadOnlyList<ConversionPreset> All { get; } =
    [
        new ConversionPreset
        {
            Id = Guid.Parse("edb78475-a5f6-44bf-9ead-3b5447fa0101"), IsBuiltIn = true,
            Name = "maximum-quality",
            DisplayName = "Maximum Quality",
            Quality = 92,
            MetadataPolicy = MetadataPolicy.PreserveAll,
            Resize = ResizeSettings.None
        },
        new ConversionPreset
        {
            Id = Guid.Parse("edb78475-a5f6-44bf-9ead-3b5447fa0102"), IsBuiltIn = true,
            Name = "balanced",
            DisplayName = "Balanced",
            Quality = 85,
            MetadataPolicy = MetadataPolicy.PreserveEssential,
            Resize = new ResizeSettings
            {
                Enabled = true,
                MaxLongEdge = 3840
            }
        },
        new ConversionPreset
        {
            Id = Guid.Parse("edb78475-a5f6-44bf-9ead-3b5447fa0103"), IsBuiltIn = true,
            Name = "small-file",
            DisplayName = "Small File",
            Quality = 76,
            MetadataPolicy = MetadataPolicy.RemoveAll,
            Resize = new ResizeSettings
            {
                Enabled = true,
                MaxLongEdge = 1920
            }
        }
    ];

    public static ConversionPreset GetByName(string presetName) =>
        All.FirstOrDefault(preset =>
            string.Equals(preset.Name, presetName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(preset.DisplayName, presetName, StringComparison.OrdinalIgnoreCase))
        ?? All[1];
}
