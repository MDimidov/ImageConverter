using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IImageConversionService
{
    Task<ConversionResult> ConvertAsync(ConversionJob job, CancellationToken cancellationToken);
}
