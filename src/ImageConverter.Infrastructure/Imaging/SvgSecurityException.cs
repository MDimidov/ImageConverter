namespace ImageConverter.Infrastructure.Imaging;

public sealed class SvgSecurityException : Exception
{
    public SvgSecurityException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public string ErrorCode { get; }
}
