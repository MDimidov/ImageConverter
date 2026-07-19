using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed record BatchStatistics(
    int Total,
    int Ready,
    int Processing,
    int Completed,
    int CompletedWithWarnings,
    int Skipped,
    int Unsupported,
    int Failed,
    int Cancelled,
    int Terminal,
    double ProgressPercentage,
    int TargetSizeJobs,
    int TargetAchieved,
    int TargetMissed,
    long TotalBytesBefore,
    long TotalBytesAfter,
    long TotalSavedBytes,
    double AverageReductionPercentage)
{
    public BatchVisualState VisualState => Failed + Cancelled + Unsupported > 0
        ? Completed == 0 && Terminal == Total && Total > 0
            ? BatchVisualState.Failed
            : BatchVisualState.PartiallyFailed
        : Terminal == Total && Total > 0
            ? BatchVisualState.Successful
            : BatchVisualState.InProgress;

    public static BatchStatistics FromJobs(IEnumerable<ConversionJob> jobs)
    {
        ArgumentNullException.ThrowIfNull(jobs);

        var snapshot = jobs.ToList();
        var total = snapshot.Count;
        var ready = snapshot.Count(job => job.Status == ConversionStatus.Ready);
        var processing = snapshot.Count(job => IsProcessing(job.Status));
        var completedWithWarnings = snapshot.Count(job => job.Status == ConversionStatus.CompletedWithWarning);
        var completed = snapshot.Count(job => job.Status is ConversionStatus.Completed or ConversionStatus.CompletedWithWarning);
        var skipped = snapshot.Count(job => job.Status == ConversionStatus.Skipped);
        var unsupported = snapshot.Count(job => job.Status == ConversionStatus.Unsupported);
        var failed = snapshot.Count(job => job.Status == ConversionStatus.Failed);
        var cancelled = snapshot.Count(job => job.Status == ConversionStatus.Cancelled);
        var terminal = completed + skipped + unsupported + failed + cancelled;
        var progress = total == 0 ? 0 : terminal / (double)total * 100;
        var targetJobs = snapshot.Count(j => j.Optimization is not null);
        var targetAchieved = snapshot.Count(j => j.Optimization?.TargetAchieved == true && j.Status is ConversionStatus.Completed or ConversionStatus.CompletedWithWarning);
        var targetMissed = snapshot.Count(j => j.Optimization is not null && !j.Optimization.TargetAchieved && BatchStatistics.IsTerminal(j.Status));
        var successful = snapshot.Where(j => j.Status is ConversionStatus.Completed or ConversionStatus.CompletedWithWarning && j.OutputSizeBytes is >= 0).ToList();
        var before = successful.Sum(j => j.SourceSizeBytes);
        var after = successful.Sum(j => j.OutputSizeBytes ?? 0);
        var saved = before - after;
        var average = successful.Count == 0 ? 0 : successful.Average(j => j.ReductionPercentage ?? 0);

        return new BatchStatistics(
            total,
            ready,
            processing,
            completed,
            completedWithWarnings,
            skipped,
            unsupported,
            failed,
            cancelled,
            terminal,
            progress, targetJobs, targetAchieved, targetMissed, before, after, saved, Math.Round(average, 2));
    }

    public static bool IsTerminal(ConversionStatus status) =>
        status is ConversionStatus.Completed
            or ConversionStatus.CompletedWithWarning
            or ConversionStatus.Skipped
            or ConversionStatus.Unsupported
            or ConversionStatus.Failed
            or ConversionStatus.Cancelled;

    private static bool IsProcessing(ConversionStatus status) =>
        status is ConversionStatus.Queued
            or ConversionStatus.Validating
            or ConversionStatus.Reading
            or ConversionStatus.Decoding
            or ConversionStatus.Transforming
            or ConversionStatus.Encoding
            or ConversionStatus.Verifying
            or ConversionStatus.EvaluatingReplacement
            or ConversionStatus.CreatingBackup
            or ConversionStatus.Replacing
            or ConversionStatus.InspectingRaw
            or ConversionStatus.ExtractingPreview
            or ConversionStatus.DevelopingRaw
            or ConversionStatus.Demosaicing
            or ConversionStatus.ApplyingWhiteBalance
            or ConversionStatus.ConvertingColorSpace
            or ConversionStatus.Running;
}
