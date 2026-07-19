using ImageConverter.Core.Enums;
using ImageConverter.Core.Presets;

namespace ImageConverter.Core.Tests;

public sealed class DefaultPresetsTests
{
    [Fact]
    public void Balanced_preset_has_expected_defaults()
    {
        var preset = DefaultPresets.GetByName("Balanced");

        Assert.Equal(85, preset.Quality);
        Assert.Equal(MetadataPolicy.PreserveEssential, preset.MetadataPolicy);
        Assert.True(preset.Resize.Enabled);
        Assert.Equal(3840, preset.Resize.MaxLongEdge);
    }

    [Fact]
    public void Unknown_preset_falls_back_to_balanced()
    {
        var preset = DefaultPresets.GetByName("does-not-exist");

        Assert.Equal("Balanced", preset.DisplayName);
    }
}
