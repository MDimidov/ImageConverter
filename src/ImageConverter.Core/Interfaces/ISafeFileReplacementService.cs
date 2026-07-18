using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface ISafeFileReplacementService
{
    Task<FileReplacementResult> ReplaceAsync(
        string originalPath,
        string convertedPath,
        ReplacementPolicy policy,
        CancellationToken cancellationToken);
}
