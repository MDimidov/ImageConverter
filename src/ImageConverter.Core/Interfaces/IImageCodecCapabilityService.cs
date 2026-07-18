using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IImageCodecCapabilityService
{
    ImageCodecCapabilities GetCapabilities();

    bool CanDecode(ImageFormat format);

    bool CanEncode(ImageFormat format);
}
