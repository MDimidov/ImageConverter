using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;
using ImageConverter.Infrastructure.FileSystem;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImageConverter.Infrastructure.Tests;

public sealed class SafeFileReplacementServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ImageConverter.Replacement.Tests", Guid.NewGuid().ToString("N"));
    private readonly SafeFileReplacementService _service = new(NullLogger<SafeFileReplacementService>.Instance);

    public SafeFileReplacementServiceTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public async Task Creates_verified_backup_before_successful_replacement()
    {
        var original = WriteFile("photo.jpg", "original");
        var converted = WriteFile("converted.jpg", "new-content");

        var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(ReplacementDecision.Replaced, result.Decision);
        Assert.Equal("new-content", await File.ReadAllTextAsync(original));
        Assert.False(File.Exists(converted));
        Assert.NotNull(result.BackupPath);
        Assert.Equal("original", await File.ReadAllTextAsync(result.BackupPath));
    }

    [Fact]
    public async Task Backup_conflicts_are_renamed_without_overwrite()
    {
        var original = WriteFile("photo.jpg", "original");
        var converted = WriteFile("converted.jpg", "new-content");
        var backupDirectory = Path.Combine(_directory, "Backup");
        Directory.CreateDirectory(backupDirectory);
        await File.WriteAllTextAsync(Path.Combine(backupDirectory, "photo.jpg"), "existing");

        var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.EndsWith("photo_1.jpg", result.BackupPath);
        Assert.Equal("existing", await File.ReadAllTextAsync(Path.Combine(backupDirectory, "photo.jpg")));
    }

    [Fact]
    public async Task Identical_paths_are_rejected()
    {
        var original = WriteFile("photo.jpg", "original");

        var result = await _service.ReplaceAsync(original, original, Policy(), CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal(ReplacementDecision.RejectedUnsafePath, result.Decision);
        Assert.Equal("original", await File.ReadAllTextAsync(original));
    }

    [Fact]
    public async Task Missing_source_is_rejected()
    {
        var converted = WriteFile("converted.jpg", "new-content");

        var result = await _service.ReplaceAsync(Path.Combine(_directory, "missing.jpg"), converted, Policy(), CancellationToken.None);

        Assert.False(result.Success);
        Assert.True(File.Exists(converted));
    }

    [Fact]
    public async Task Missing_converted_output_is_rejected()
    {
        var original = WriteFile("photo.jpg", "original");

        var result = await _service.ReplaceAsync(original, Path.Combine(_directory, "missing.jpg"), Policy(), CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal("original", await File.ReadAllTextAsync(original));
    }

    [Fact]
    public async Task Zero_byte_output_is_rejected()
    {
        var original = WriteFile("photo.jpg", "original");
        var converted = WriteFile("converted.jpg", string.Empty);

        var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal(ReplacementFailureCode.ZeroByteOutput, result.FailureCode);
        Assert.Equal("original", await File.ReadAllTextAsync(original));
    }

    [Fact]
    public async Task Cross_extension_replacement_moves_verified_output_then_removes_original()
    {
        var original = WriteFile("photo.png", "original");
        var converted = WriteFile("converted.jpg", "new-content");

        var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(ReplacementDecision.Replaced, result.Decision);
        Assert.False(File.Exists(original));
        Assert.NotNull(result.FinalPath);
        Assert.Equal("new-content", await File.ReadAllTextAsync(result.FinalPath!));
        Assert.NotNull(result.BackupPath);
        Assert.Equal("original", await File.ReadAllTextAsync(result.BackupPath!));
    }

    [Theory]
    [InlineData("photo.svg")]
    [InlineData("photo.nef")]
    [InlineData("photo.cr2")]
    public async Task Input_only_source_formats_are_replaced_by_verified_cross_format_output(string sourceName)
    {
        var original = WriteFile(sourceName, "original-source-content");
        var converted = WriteFile("converted.webp", "smaller-output");

        var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.False(File.Exists(original));
        Assert.NotNull(result.FinalPath);
        Assert.Equal("smaller-output", await File.ReadAllTextAsync(result.FinalPath!));
    }

    [Fact]
    public async Task Relative_backup_folder_resolves_under_source_directory()
    {
        var original = WriteFile("photo.jpg", "original");
        var converted = WriteFile("converted.jpg", "new-content");

        var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.NotNull(result.BackupPath);
        Assert.Equal(Path.Combine(_directory, "Backup"), Path.GetDirectoryName(result.BackupPath));
    }

    [Fact]
    public async Task Backup_directory_path_must_not_be_file()
    {
        var original = WriteFile("photo.jpg", "original");
        var converted = WriteFile("converted.jpg", "new-content");
        WriteFile("Backup", "not a directory");

        var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal(ReplacementDecision.Failed, result.Decision);
        Assert.Equal("original", await File.ReadAllTextAsync(original));
        Assert.True(File.Exists(converted));
    }

    [Fact]
    public async Task Read_only_source_is_reported_without_deleting_converted_output()
    {
        var original = WriteFile("photo.jpg", "original");
        var converted = WriteFile("converted.jpg", "new-content");
        File.SetAttributes(original, File.GetAttributes(original) | FileAttributes.ReadOnly);

        try
        {
            var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

            Assert.False(result.Success);
            Assert.Contains("read-only", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("original", await File.ReadAllTextAsync(original));
            Assert.True(File.Exists(converted));
        }
        finally
        {
            File.SetAttributes(original, File.GetAttributes(original) & ~FileAttributes.ReadOnly);
        }
    }

    [Fact]
    public async Task Cancellation_before_replacement_preserves_source()
    {
        var original = WriteFile("photo.jpg", "original");
        var converted = WriteFile("converted.jpg", "new-content");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await _service.ReplaceAsync(original, converted, Policy(), cts.Token);

        Assert.False(result.Success);
        Assert.Equal(ReplacementDecision.RejectedCancelled, result.Decision);
        Assert.Equal("original", await File.ReadAllTextAsync(original));
    }

    [Fact]
    public async Task Timestamps_are_preserved_when_enabled()
    {
        var original = WriteFile("photo.jpg", "original");
        var converted = WriteFile("converted.jpg", "new-content");
        var created = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var written = new DateTime(2021, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetCreationTimeUtc(original, created);
        File.SetLastWriteTimeUtc(original, written);

        var result = await _service.ReplaceAsync(original, converted, Policy(), CancellationToken.None);

        Assert.True(result.Success, result.ErrorMessage);
        Assert.Equal(created, File.GetCreationTimeUtc(original));
        Assert.Equal(written, File.GetLastWriteTimeUtc(original));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(_directory, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static ReplacementPolicy Policy() => new()
    {
        ReplaceOriginal = true,
        CreateBackup = true,
        BackupMode = BackupMode.SiblingFolder,
        BackupFolderName = "Backup",
        PreserveTimestamps = true
    };
}
