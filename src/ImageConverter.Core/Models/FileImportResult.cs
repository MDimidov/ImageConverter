namespace ImageConverter.Core.Models;

public sealed class FileImportResult
{
    public IReadOnlyList<ConversionJob> AddedJobs { get; init; } = [];

    public IReadOnlyList<string> DuplicatePaths { get; init; } = [];

    public IReadOnlyList<string> UnsupportedPaths { get; init; } = [];
}
