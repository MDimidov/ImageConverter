using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IImageInspector
{
    Task<BasicImageInfo> InspectAsync(string path, CancellationToken cancellationToken);
}
