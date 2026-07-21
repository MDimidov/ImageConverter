using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Validation;

public static class PresetValidator
{
    public const int CurrentSchemaVersion = 1;
    public const int MaximumNameLength = 80;
    public const int MaximumDescriptionLength = 500;

    public static (bool IsValid, Phase8ErrorCode ErrorCode, string? Message, IReadOnlyList<string> Warnings) Validate(ConversionPreset? preset)
    {
        if (preset is null || preset.Id == Guid.Empty) return Invalid("Preset ID is required.");
        var name = preset.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > MaximumNameLength) return Invalid($"Preset name must contain 1-{MaximumNameLength} characters.");
        if (preset.Description?.Length > MaximumDescriptionLength) return Invalid($"Preset description cannot exceed {MaximumDescriptionLength} characters.");
        if (preset.SchemaVersion is < 1 or > CurrentSchemaVersion)
            return (false, Phase8ErrorCode.PresetSchemaUnsupported, "Preset schema is not supported.", []);
        var settings = preset.Settings;
        if (settings is not null && (settings.Quality is < 1 or > 100 || !Enum.IsDefined(settings.OutputMode) || !Enum.IsDefined(settings.OutputFormat)))
            return Invalid("Preset contains invalid conversion settings.");
        var warnings = settings?.ReplacementPolicy.ReplaceOriginal == true
            ? new[] { "Replacement remains subject to explicit destructive confirmation." }
            : [];
        return (true, Phase8ErrorCode.None, null, warnings);
    }

    public static bool HasDuplicateName(IEnumerable<ConversionPreset> presets, string name, Guid? exceptId = null) =>
        presets.Any(p => p.Id != exceptId && string.Equals(p.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));

    private static (bool, Phase8ErrorCode, string, IReadOnlyList<string>) Invalid(string message) =>
        (false, Phase8ErrorCode.InvalidPreset, message, []);
}
