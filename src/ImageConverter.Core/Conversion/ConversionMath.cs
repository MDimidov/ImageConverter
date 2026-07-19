namespace ImageConverter.Core.Conversion;

public static class ConversionMath
{
    public static double CalculateReductionPercentage(long sourceBytes, long outputBytes)
    {
        if (sourceBytes <= 0)
        {
            return 0;
        }

        return Math.Round((sourceBytes - outputBytes) / (double)sourceBytes * 100, 2);
    }
}
