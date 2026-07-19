using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IFileFormatDetector
{
    Task<DetectedFileFormat> DetectAsync(string path, CancellationToken cancellationToken);
}
