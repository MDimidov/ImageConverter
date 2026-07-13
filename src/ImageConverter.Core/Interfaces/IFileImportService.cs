using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IFileImportService
{
    Task<FileImportResult> ImportFilesAsync(
        IEnumerable<string> paths,
        ConversionSettings settings,
        CancellationToken cancellationToken);

    IAsyncEnumerable<string> EnumerateFilesAsync(
        string folderPath,
        bool recursive,
        CancellationToken cancellationToken);
}
