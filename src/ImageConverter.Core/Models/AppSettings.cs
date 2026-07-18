using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class AppSettings
{
    public GeneralSettings General { get; init; } = new();

    public ConversionDefaults Conversion { get; init; } = new();

    public FileSettings Files { get; init; } = new();

    public SafetySettings Safety { get; init; } = new();

    public static AppSettings Default => new();
}

public sealed class GeneralSettings
{
    public string Theme { get; init; } = "System";

    public int MaxConcurrentJobs { get; init; } = 4;

    public bool RememberLastSettings { get; init; } = true;
}

public sealed class ConversionDefaults
{
    public string DefaultPreset { get; init; } = "Balanced";

    public OutputMode DefaultOutputMode { get; init; } = OutputMode.OneFormatForAll;

    public ImageFormat DefaultOutputFormat { get; init; } = ImageFormat.WebP;

    public bool RecursiveFolderScanning { get; init; }
}

public sealed class FileSettings
{
    public string DefaultOutputLocation { get; init; } = "Subfolder";

    public string DefaultSubfolderName { get; init; } = "Converted";

    public string NameConflictBehavior { get; init; } = "AutoRename";
}

public sealed class SafetySettings
{
    public bool ReplaceOriginals { get; init; }

    public bool ReplaceOnlyIfSmaller { get; init; } = true;

    public double MinimumReductionPercentage { get; init; }

    public bool CreateBackup { get; init; } = true;

    public BackupMode BackupMode { get; init; } = BackupMode.SiblingFolder;

    public string BackupFolderName { get; init; } = "Backup";

    public string? CustomBackupFolder { get; init; }

    public bool PreserveTimestamps { get; init; } = true;

    public bool AllowTransparencyLoss { get; init; }

    public bool AllowAnimationLoss { get; init; }

    public ReplacementPolicy ToReplacementPolicy() => new()
    {
        ReplaceOriginal = ReplaceOriginals,
        ReplaceOnlyIfSmaller = ReplaceOnlyIfSmaller,
        MinimumReductionPercentage = MinimumReductionPercentage,
        CreateBackup = CreateBackup,
        BackupMode = BackupMode,
        BackupFolderName = string.IsNullOrWhiteSpace(BackupFolderName) ? "Backup" : BackupFolderName,
        CustomBackupFolder = CustomBackupFolder,
        PreserveTimestamps = PreserveTimestamps,
        AllowTransparencyLoss = AllowTransparencyLoss,
        AllowAnimationLoss = AllowAnimationLoss
    };
}
