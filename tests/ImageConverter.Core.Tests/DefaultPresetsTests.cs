using FluentAssertions;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Presets;

namespace ImageConverter.Core.Tests;

public sealed class DefaultPresetsTests
{
    [Fact]
    public void Balanced_preset_has_expected_defaults()
    {
        var preset = DefaultPresets.GetByName("Balanced");

        preset.Quality.Should().Be(85);
        preset.MetadataPolicy.Should().Be(MetadataPolicy.PreserveEssential);
        preset.Resize.Enabled.Should().BeTrue();
        preset.Resize.MaxLongEdge.Should().Be(3840);
    }

    [Fact]
    public void Unknown_preset_falls_back_to_balanced()
    {
        var preset = DefaultPresets.GetByName("does-not-exist");

        preset.DisplayName.Should().Be("Balanced");
    }
}
