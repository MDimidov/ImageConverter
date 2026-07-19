using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Conversion;

public static class FramePathGenerator
{
    public static int GetDigitCount(int frameCount) => Math.Max(4, Math.Max(1, frameCount).ToString().Length);

    public static string CreateFrameFileName(string sourcePath, int oneBasedFrameNumber, int frameCount, ImageFormat format)
    {
        if (oneBasedFrameNumber < 1 || oneBasedFrameNumber > frameCount) throw new ArgumentOutOfRangeException(nameof(oneBasedFrameNumber));
        return $"{Path.GetFileNameWithoutExtension(sourcePath)}_frame_{oneBasedFrameNumber.ToString($"D{GetDigitCount(frameCount)}")}{format.GetExtension()}";
    }
}
