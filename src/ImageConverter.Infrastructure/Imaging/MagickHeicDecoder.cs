using System.Reflection;
using ImageConverter.Core.Models;
using ImageMagick;
using NetVips;

namespace ImageConverter.Infrastructure.Imaging;

internal sealed class MagickHeicDecoder
{
    private const string ProbeResourceName = "ImageConverter.Infrastructure.Assets.rainbow-451x461.heic";

    public string Description => "Magick.NET Q8 x64 / ImageMagick libheif delegate";

    public bool IsDecoderAdvertised => MagickNET.SupportedFormats.Any(
        format => (format.Format is MagickFormat.Heic or MagickFormat.Heif) && format.SupportsReading);

    public bool IsEncoderAdvertised => MagickNET.SupportedFormats.Any(
        format => format.Format == MagickFormat.Heic && format.SupportsWriting);

    public ImageDimensions ReadDimensions(string path)
    {
        using var image = new MagickImage();
        image.Ping(path);
        return new ImageDimensions(checked((int)image.Width), checked((int)image.Height));
    }

    public Image Decode(string path)
    {
        using var image = new MagickImage(path);
        image.AutoOrient();
        image.ColorSpace = ColorSpace.sRGB;
        return Image.NewFromBuffer(image.ToByteArray(MagickFormat.Png));
    }

    public bool ProbeDecode(out string? failureReason)
    {
        try
        {
            if (!IsDecoderAdvertised)
            {
                failureReason = "The packaged ImageMagick runtime does not advertise a HEIC/HEIF read delegate.";
                return false;
            }

            using var stream = typeof(MagickHeicDecoder).Assembly.GetManifestResourceStream(ProbeResourceName)
                ?? throw new InvalidOperationException("The embedded HEIC capability probe is missing.");
            using var image = new MagickImage(stream);
            failureReason = image.Width > 0 && image.Height > 0
                ? null
                : "The packaged HEIC decoder returned invalid dimensions.";
            return failureReason is null;
        }
        catch (Exception exception)
        {
            failureReason = $"{exception.GetType().Name}: {exception.Message}";
            return false;
        }
    }
}
