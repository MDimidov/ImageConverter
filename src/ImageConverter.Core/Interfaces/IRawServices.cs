using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IRawCapabilityService
{
    RawCapabilities GetCapabilities();
    bool CanInspect(ImageFormat format);
    bool CanExtractPreview(ImageFormat format);
    bool CanDevelop(ImageFormat format);
}

public interface IRawImageInspector
{
    Task<RawImageInfo> InspectAsync(string sourcePath, CancellationToken cancellationToken);
}

public interface IRawImageProcessor
{
    Task<RawProcessingResult> ProcessAsync(string sourcePath, string destinationPath, RawDevelopmentSettings settings, RawLimits limits, IProgress<ConversionProgress>? progress, CancellationToken cancellationToken);
}
