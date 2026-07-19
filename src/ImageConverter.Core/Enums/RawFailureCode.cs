namespace ImageConverter.Core.Enums;

public enum RawFailureCode
{
    None, BackendUnavailable, UnsupportedRawFormat, CorruptNef, CorruptCr2,
    UnsupportedCameraModel, PreviewUnavailable, PreviewCorrupt, FullDevelopmentUnavailable,
    FullDevelopmentFailed, DemosaicFailed, WhiteBalanceFailed, ColorConversionFailed,
    OrientationFailed, DimensionsExceedLimit, FileSizeExceedsLimit, ProcessTimeout,
    Cancelled, BackendLaunchFailed, OutputVerificationFailed, ReplacementRejected
}
