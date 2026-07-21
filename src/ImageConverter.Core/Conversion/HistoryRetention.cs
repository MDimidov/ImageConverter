using ImageConverter.Core.Models;

namespace ImageConverter.Core.Conversion;

public static class HistoryRetention
{
    public static IReadOnlyList<ConversionHistoryEntry> Apply(IEnumerable<ConversionHistoryEntry> entries, HistoryOptions options, DateTimeOffset now)
    {
        var safe = options.Sanitize(); var cutoff = now.AddDays(-safe.RetentionDays);
        return entries.Where(x => x.Timestamp >= cutoff).OrderByDescending(x => x.Timestamp).ThenByDescending(x => x.Id).Take(safe.MaximumEntries).ToList();
    }
}
