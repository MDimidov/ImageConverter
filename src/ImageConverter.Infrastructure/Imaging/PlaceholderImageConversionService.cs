using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class PlaceholderImageConversionService : IImageConversionService
{
    public Task<ConversionResult> ConvertAsync(
        ConversionJob job,
        IProgress<ConversionProgress>? progress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(ConversionResult.NotImplemented());
    }
}
