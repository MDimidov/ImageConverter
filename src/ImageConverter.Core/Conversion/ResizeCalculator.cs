using ImageConverter.Core.Models;

namespace ImageConverter.Core.Conversion;

public static class ResizeCalculator
{
    public static ImageDimensions Calculate(ImageDimensions source, ResizeSettings resize)
    {
        if (source.Width <= 0 || source.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(source), "Image dimensions must be greater than zero.");
        }

        if (!resize.Enabled || resize.MaxLongEdge is null)
        {
            return source;
        }

        var maxLongEdge = resize.MaxLongEdge.Value;
        if (maxLongEdge <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(resize), "Maximum long edge must be greater than zero.");
        }

        var currentLongEdge = Math.Max(source.Width, source.Height);
        if (currentLongEdge <= maxLongEdge)
        {
            return source;
        }

        var scale = (double)maxLongEdge / currentLongEdge;
        return new ImageDimensions(
            Math.Max(1, (int)Math.Round(source.Width * scale)),
            Math.Max(1, (int)Math.Round(source.Height * scale)));
    }
}
