using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IImageConversionService
{
    Task<ConversionResult> ConvertAsync(
        ConversionJob job,
        IProgress<ConversionProgress>? progress,
        CancellationToken cancellationToken);
}
