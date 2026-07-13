using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using NetVips;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class NetVipsImageInspector : IImageInspector
{
    private readonly IFileFormatDetector _fileFormatDetector;

    public NetVipsImageInspector(IFileFormatDetector fileFormatDetector)
    {
        _fileFormatDetector = fileFormatDetector;
    }

    public async Task<BasicImageInfo> InspectAsync(string path, CancellationToken cancellationToken)
    {
        var formatResult = await _fileFormatDetector.DetectAsync(path, cancellationToken);
        var fileInfo = new FileInfo(path);

        if (!formatResult.IsSupported)
        {
            return new BasicImageInfo
            {
                Path = path,
                FileName = fileInfo.Name,
                Format = formatResult.Format,
                FileSizeBytes = fileInfo.Exists ? fileInfo.Length : 0,
                IsSupported = false,
                WarningOrError = formatResult.Warning ?? "Unsupported file format."
            };
        }

        try
        {
            using var image = await Task.Run(() => Image.NewFromFile(path, access: Enums.Access.Sequential), cancellationToken);
            return new BasicImageInfo
            {
                Path = path,
                FileName = fileInfo.Name,
                Format = formatResult.Format,
                FileSizeBytes = fileInfo.Length,
                Width = image.Width,
                Height = image.Height,
                IsSupported = true,
                WarningOrError = formatResult.Warning
            };
        }
        catch (Exception exception)
        {
            return new BasicImageInfo
            {
                Path = path,
                FileName = fileInfo.Name,
                Format = formatResult.Format == ImageFormat.Unknown ? ImageFormat.Unknown : formatResult.Format,
                FileSizeBytes = fileInfo.Exists ? fileInfo.Length : 0,
                IsSupported = false,
                WarningOrError = exception.Message
            };
        }
    }
}
