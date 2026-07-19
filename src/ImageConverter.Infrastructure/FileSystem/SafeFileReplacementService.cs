using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using Microsoft.Extensions.Logging;

namespace ImageConverter.Infrastructure.FileSystem;

public sealed class SafeFileReplacementService : ISafeFileReplacementService
{
    private readonly ILogger<SafeFileReplacementService> _logger;

    public SafeFileReplacementService(ILogger<SafeFileReplacementService> logger)
    {
        _logger = logger;
    }

    public Task<FileReplacementResult> ReplaceAsync(
        string originalPath,
        string convertedPath,
        ReplacementPolicy policy,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(policy);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var originalFullPath = NormalizePath(originalPath);
            var convertedFullPath = NormalizePath(convertedPath);

            if (Path.GetExtension(originalFullPath) is var rawExtension &&
                (rawExtension.Equals(".nef", StringComparison.OrdinalIgnoreCase) || rawExtension.Equals(".cr2", StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("RAW replacement rejected defensively for {OriginalPath}.", originalFullPath);
                return Task.FromResult(Fail(originalFullPath, convertedFullPath, ReplacementDecision.RejectedRawSource, ReplacementFailureCode.RawSourceRejected, "RAW source files are never replaced."));
            }

            if (string.Equals(originalFullPath, convertedFullPath, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(Fail(originalFullPath, convertedFullPath, ReplacementDecision.RejectedUnsafePath, ReplacementFailureCode.UnsafePath, "Original and converted paths are identical."));
            }

            if (!File.Exists(originalFullPath))
            {
                return Task.FromResult(Fail(originalFullPath, convertedFullPath, ReplacementDecision.Failed, ReplacementFailureCode.UnsafePath, "Original file does not exist."));
            }

            if (!File.Exists(convertedFullPath))
            {
                return Task.FromResult(Fail(originalFullPath, convertedFullPath, ReplacementDecision.RejectedVerificationFailure, ReplacementFailureCode.VerificationFailed, "Converted file does not exist."));
            }

            var originalInfo = new FileInfo(originalFullPath);
            var convertedInfo = new FileInfo(convertedFullPath);
            if (convertedInfo.Length <= 0)
            {
                return Task.FromResult(Fail(originalFullPath, convertedFullPath, ReplacementDecision.RejectedVerificationFailure, ReplacementFailureCode.ZeroByteOutput, "Converted file is empty."));
            }

            if (!string.Equals(Path.GetExtension(originalFullPath), Path.GetExtension(convertedFullPath), StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(Fail(originalFullPath, convertedFullPath, ReplacementDecision.RejectedUnsafePath, ReplacementFailureCode.UnsafePath, "Cross-extension replacement is not supported in Phase 3."));
            }

            var originalCreationTimeUtc = originalInfo.CreationTimeUtc;
            var originalLastWriteTimeUtc = originalInfo.LastWriteTimeUtc;
            var originalAttributes = originalInfo.Attributes;
            if (originalAttributes.HasFlag(FileAttributes.ReadOnly))
            {
                return Task.FromResult(Fail(originalFullPath, convertedFullPath, ReplacementDecision.Failed, ReplacementFailureCode.AtomicReplaceFailed, "Original file is read-only. Replacement was skipped."));
            }

            string? backupPath = null;

            if (policy.CreateBackup)
            {
                backupPath = CreateBackup(originalFullPath, convertedFullPath, policy, originalInfo.Length);
                _logger.LogInformation("Backup verified for {OriginalPath} at {BackupPath}.", originalFullPath, backupPath);
            }

            cancellationToken.ThrowIfCancellationRequested();
            _logger.LogInformation("Starting atomic replacement for {OriginalPath} with {ConvertedPath}.", originalFullPath, convertedFullPath);

            File.Replace(convertedFullPath, originalFullPath, null, ignoreMetadataErrors: true);

            var finalInfo = new FileInfo(originalFullPath);
            if (!finalInfo.Exists || finalInfo.Length <= 0)
            {
                return Task.FromResult(Fail(originalFullPath, originalFullPath, ReplacementDecision.Failed, ReplacementFailureCode.AtomicReplaceFailed, "Final file verification failed after replacement.", backupPath));
            }

            if (policy.PreserveTimestamps)
            {
                File.SetCreationTimeUtc(originalFullPath, originalCreationTimeUtc);
                File.SetLastWriteTimeUtc(originalFullPath, originalLastWriteTimeUtc);
                _logger.LogInformation("Restored timestamps for {OriginalPath}.", originalFullPath);
            }

            File.SetAttributes(originalFullPath, finalInfo.Attributes | (originalAttributes & FileAttributes.ReadOnly));

            return Task.FromResult(new FileReplacementResult
            {
                Success = true,
                Decision = ReplacementDecision.Replaced,
                FailureCode = ReplacementFailureCode.None,
                OriginalPath = originalFullPath,
                FinalPath = originalFullPath,
                BackupPath = backupPath
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Replacement cancelled for {OriginalPath}.", originalPath);
            return Task.FromResult(Fail(originalPath, convertedPath, ReplacementDecision.RejectedCancelled, ReplacementFailureCode.Cancelled, "Replacement was cancelled."));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            _logger.LogError(exception, "Replacement failed for {OriginalPath}.", originalPath);
            return Task.FromResult(Fail(originalPath, convertedPath, ReplacementDecision.Failed, ReplacementFailureCode.AtomicReplaceFailed, exception.Message));
        }
    }

    private static string NormalizePath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        var root = Path.GetPathRoot(fullPath);
        if (string.IsNullOrWhiteSpace(root) || string.Equals(fullPath.TrimEnd(Path.DirectorySeparatorChar), root.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Unsafe file path.", nameof(path));
        }

        return fullPath;
    }

    private static string CreateBackup(string originalPath, string convertedPath, ReplacementPolicy policy, long expectedSize)
    {
        var sourceDirectory = Path.GetDirectoryName(originalPath) ?? throw new InvalidOperationException("Original path has no directory.");
        var backupDirectory = policy.BackupMode == BackupMode.CustomFolder && !string.IsNullOrWhiteSpace(policy.CustomBackupFolder)
            ? policy.CustomBackupFolder
            : Path.Combine(sourceDirectory, string.IsNullOrWhiteSpace(policy.BackupFolderName) ? "Backup" : policy.BackupFolderName);

        if (File.Exists(backupDirectory))
        {
            throw new IOException("Backup directory path resolves to an existing file.");
        }

        Directory.CreateDirectory(backupDirectory);
        backupDirectory = Path.GetFullPath(backupDirectory);
        var backupPath = CreateUniqueBackupPath(backupDirectory, Path.GetFileNameWithoutExtension(originalPath), Path.GetExtension(originalPath));
        if (string.Equals(Path.GetFullPath(backupPath), Path.GetFullPath(originalPath), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFullPath(backupPath), Path.GetFullPath(convertedPath), StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("Backup path is unsafe.");
        }

        File.Copy(originalPath, backupPath, overwrite: false);
        var backupInfo = new FileInfo(backupPath);
        if (!backupInfo.Exists || backupInfo.Length != expectedSize)
        {
            throw new IOException("Backup verification failed.");
        }

        return backupInfo.FullName;
    }

    private static string CreateUniqueBackupPath(string directory, string baseName, string extension)
    {
        var candidate = Path.Combine(directory, baseName + extension);
        var index = 1;
        while (File.Exists(candidate))
        {
            candidate = Path.Combine(directory, $"{baseName}_{index}{extension}");
            index++;
        }

        return candidate;
    }

    private static FileReplacementResult Fail(
        string? originalPath,
        string? finalPath,
        ReplacementDecision decision,
        ReplacementFailureCode failureCode,
        string errorMessage,
        string? backupPath = null) => new()
        {
            Success = false,
            Decision = decision,
            FailureCode = failureCode,
            OriginalPath = originalPath,
            FinalPath = finalPath,
            BackupPath = backupPath,
            ErrorMessage = errorMessage
        };
}
