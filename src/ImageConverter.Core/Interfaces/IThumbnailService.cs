using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IThumbnailService
{
    Task<ThumbnailData> GetThumbnailAsync(string path, CancellationToken cancellationToken);
}
