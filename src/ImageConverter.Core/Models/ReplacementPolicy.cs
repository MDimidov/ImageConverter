using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class ReplacementPolicy
{
    public bool ReplaceOriginal { get; init; }

    public bool ReplaceOnlyIfSmaller { get; init; } = true;

    public double MinimumReductionPercentage { get; init; }

    public bool CreateBackup { get; init; } = true;

    public BackupMode BackupMode { get; init; } = BackupMode.SiblingFolder;

    public string BackupFolderName { get; init; } = "Backup";

    public string? CustomBackupFolder { get; init; }

    public bool PreserveTimestamps { get; init; } = true;

    public bool AllowTransparencyLoss { get; init; }

    public bool AllowAnimationLoss { get; init; }
}
