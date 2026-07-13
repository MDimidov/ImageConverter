using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class PlaceholderThumbnailService : IThumbnailService
{
    public Task<ThumbnailData> GetThumbnailAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new ThumbnailData
        {
            IsPlaceholder = true,
            MimeType = "application/octet-stream"
        });
    }
}
