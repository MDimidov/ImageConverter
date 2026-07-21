using ImageConverter.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImageConverter.Infrastructure.Configuration;

public sealed class ApplicationPaths : IApplicationPaths
{
    public bool IsPortable { get; }
    public string DataDirectory { get; }
    public string SettingsPath => Path.Combine(DataDirectory, "settings.json");
    public string PresetsPath => Path.Combine(DataDirectory, "presets.json");
    public string HistoryPath => Path.Combine(DataDirectory, "history.db");
    public string LogsDirectory => Path.Combine(DataDirectory, "Logs");
    public string TemporaryDirectory => Path.Combine(Path.GetTempPath(), "ImageConverter");

    public ApplicationPaths(ILogger<ApplicationPaths> logger)
    {
        var app = AppContext.BaseDirectory; var marker = File.Exists(Path.Combine(app, "portable.mode"));
        var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ImageConverter");
        if (marker)
        {
            try { DataDirectory = Path.Combine(app, "Data"); Directory.CreateDirectory(DataDirectory); IsPortable = true; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { DataDirectory = profile; Directory.CreateDirectory(profile); logger.LogWarning(ex, "Portable data directory unavailable; using user profile."); }
        }
        else { DataDirectory = profile; Directory.CreateDirectory(profile); }
        Directory.CreateDirectory(LogsDirectory);
        logger.LogInformation("Portable mode {Portable}; data directory {DataDirectory}.", IsPortable, DataDirectory);
    }
}
