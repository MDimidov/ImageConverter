namespace ImageConverter.Core.Enums;

public enum ConversionStatus
{
    Pending = 0,
    Inspecting = 1,
    Ready = 2,
    Queued = 3,
    Validating = 4,
    Reading = 5,
    Decoding = 6,
    Transforming = 7,
    Encoding = 8,
    Verifying = 9,
    EvaluatingReplacement = 10,
    CreatingBackup = 11,
    Replacing = 12,
    Completed = 13,
    CompletedWithWarning = 14,
    Skipped = 15,
    Unsupported = 16,
    Failed = 17,
    Cancelled = 18,
    Paused = 19,
    Running = 20,
    InspectingRaw = 21,
    ExtractingPreview = 22,
    DevelopingRaw = 23,
    Demosaicing = 24,
    ApplyingWhiteBalance = 25,
    ConvertingColorSpace = 26
}
