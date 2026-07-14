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
    Completed = 10,
    Skipped = 11,
    Failed = 12,
    Cancelled = 13,
    Paused = 14,
    Running = 15
}
