using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IPresetStore
{
    Task<IReadOnlyList<ConversionPreset>> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(IReadOnlyList<ConversionPreset> presets, CancellationToken cancellationToken);
    Task ExportAsync(string path, IReadOnlyList<ConversionPreset> presets, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversionPreset>> ImportAsync(string path, PresetConflictResolution resolution, IReadOnlyList<ConversionPreset> existing, CancellationToken cancellationToken);
}

public interface IConversionHistoryStore
{
    Task InitializeAsync(CancellationToken cancellationToken);
    Task AddAsync(ConversionHistoryEntry entry, HistoryOptions options, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversionHistoryEntry>> QueryAsync(HistoryQuery query, CancellationToken cancellationToken);
    Task RemoveAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
    Task ClearAsync(CancellationToken cancellationToken);
    Task ExportCsvAsync(string path, HistoryQuery query, CancellationToken cancellationToken);
}

public interface IComparisonPreviewService
{
    Task<ComparisonPreview> CreateAsync(ComparisonRequest request, CancellationToken cancellationToken);
}

public interface IApplicationPaths
{
    bool IsPortable { get; }
    string DataDirectory { get; }
    string SettingsPath { get; }
    string PresetsPath { get; }
    string HistoryPath { get; }
    string LogsDirectory { get; }
    string TemporaryDirectory { get; }
}
