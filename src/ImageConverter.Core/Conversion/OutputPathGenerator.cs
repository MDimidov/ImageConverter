using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Conversion;

public sealed class OutputPathGenerator
{
    public string CreateDestinationPath(string sourcePath, ImageFormat outputFormat)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        var sourceFullPath = Path.GetFullPath(sourcePath);
        var sourceDirectory = Path.GetDirectoryName(sourceFullPath)
            ?? throw new InvalidOperationException("Source path does not have a directory.");
        var convertedDirectory = Path.Combine(sourceDirectory, "Converted");
        var extension = outputFormat.GetExtension();
        var baseName = Path.GetFileNameWithoutExtension(sourceFullPath) + "_converted";
        var candidate = Path.Combine(convertedDirectory, baseName + extension);
        var index = 1;

        while (Path.Exists(candidate) || string.Equals(Path.GetFullPath(candidate), sourceFullPath, StringComparison.OrdinalIgnoreCase))
        {
            candidate = Path.Combine(convertedDirectory, $"{baseName}_{index}{extension}");
            index++;
        }

        if (string.Equals(Path.GetFullPath(candidate), sourceFullPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Destination path must not equal source path.");
        }

        return candidate;
    }
}
