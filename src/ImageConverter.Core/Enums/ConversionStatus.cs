namespace ImageConverter.Core.Enums;

public enum ConversionStatus
{
    Pending = 0,
    Inspecting = 1,
    Ready = 2,
    Queued = 3,
    Running = 4,
    Paused = 5,
    Completed = 6,
    Skipped = 7,
    Failed = 8,
    Cancelled = 9
}
