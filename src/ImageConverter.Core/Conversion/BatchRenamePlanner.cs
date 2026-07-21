using System.Globalization;
using System.Text.RegularExpressions;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Conversion;

public sealed partial class BatchRenamePlanner
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };

    public RenamePlanResult Plan(IEnumerable<RenameItem> input, BatchRenameSettings settings, string outputDirectory, DateTimeOffset now, int maximumPathLength = 240)
    {
        if (!settings.Enabled) return new() { Items = input.Select((x, i) => new RenamePlanItem(x.JobId, x.SourcePath, Path.GetFileNameWithoutExtension(x.SourcePath) + x.OutputFormat.GetExtension(), Path.Combine(outputDirectory, Path.GetFileNameWithoutExtension(x.SourcePath) + x.OutputFormat.GetExtension()), i)).ToList() };
        if (string.IsNullOrWhiteSpace(settings.Template) || Path.IsPathRooted(settings.Template) || settings.Template.Contains("..", StringComparison.Ordinal) || settings.IndexIncrement == 0)
            return Error("Rename template is invalid or unsafe.");
        var items = new List<RenamePlanItem>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ordered = input.OrderBy(x => Path.GetFullPath(x.SourcePath), StringComparer.OrdinalIgnoreCase).ToList();
        for (var ordinal = 0; ordinal < ordered.Count; ordinal++)
        {
            var item = ordered[ordinal];
            var index = checked(settings.StartIndex + ordinal * settings.IndexIncrement);
            var name = Expand(settings.Template, item, index, now);
            name = settings.Prefix + name + settings.Suffix;
            if (settings.ReplaceSpaces) name = name.Replace(" ", settings.SpaceReplacement, StringComparison.Ordinal);
            name = settings.CaseConversion switch { RenameCaseConversion.Lower => name.ToLowerInvariant(), RenameCaseConversion.Upper => name.ToUpperInvariant(), _ => name };
            name = Sanitize(name, settings.InvalidCharacterReplacement);
            if (string.IsNullOrWhiteSpace(name) || Reserved.Contains(name)) return Error($"Output name '{name}' is reserved or empty.");
            var extension = item.OutputFormat.GetExtension();
            var candidate = name + extension;
            for (var n = 1; !used.Add(candidate) || File.Exists(Path.Combine(outputDirectory, candidate)); n++) candidate = $"{name}_{n}{extension}";
            var full = Path.GetFullPath(Path.Combine(outputDirectory, candidate));
            if (!full.StartsWith(Path.GetFullPath(outputDirectory) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || full.Length > maximumPathLength)
                return Error("Planned output path is unsafe or too long.");
            items.Add(new(item.JobId, item.SourcePath, candidate, full, index));
        }
        return new() { Items = items };
    }

    private static string Expand(string template, RenameItem item, int index, DateTimeOffset now) => TokenRegex().Replace(template, match =>
    {
        var token = match.Groups[1].Value.ToLowerInvariant(); var format = match.Groups[2].Success ? match.Groups[2].Value : null;
        return token switch
        {
            "name" => Path.GetFileNameWithoutExtension(item.SourcePath), "ext" => item.OutputFormat.GetExtension().TrimStart('.'),
            "sourceext" => Path.GetExtension(item.SourcePath).TrimStart('.'), "index" => format is null ? index.ToString(CultureInfo.InvariantCulture) : index.ToString(format, CultureInfo.InvariantCulture),
            "date" => now.ToString(format ?? "yyyyMMdd", CultureInfo.InvariantCulture), "width" => item.Width.ToString(CultureInfo.InvariantCulture),
            "height" => item.Height.ToString(CultureInfo.InvariantCulture), "preset" => item.PresetName, "format" => item.OutputFormat.ToString(), _ => throw new FormatException($"Unsupported rename token: {token}.")
        };
    });

    private static string Sanitize(string value, char replacement)
    {
        var invalid = Path.GetInvalidFileNameChars().Concat(['<','>',':','"','/','\\','|','?','*']).ToHashSet();
        return new string(value.Select(c => invalid.Contains(c) || char.IsControl(c) ? replacement : c).ToArray()).Trim().TrimEnd('.', ' ');
    }
    private static RenamePlanResult Error(string message) => new() { ErrorCode = Phase8ErrorCode.InvalidRenameTemplate, ErrorMessage = message };
    [GeneratedRegex(@"\{([A-Za-z]+)(?::([^{}]+))?\}", RegexOptions.CultureInvariant)] private static partial Regex TokenRegex();
}
