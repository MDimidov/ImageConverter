using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.Core.Tests;

public sealed class BatchStatisticsTests
{
    [Fact]
    public void Six_completed_items_are_complete()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed));

        Assert.Equal(6, statistics.Completed);
        Assert.Equal(6, statistics.Terminal);
        Assert.Equal(100, statistics.ProgressPercentage);
    }

    [Fact]
    public void Completed_with_warning_counts_as_completed_and_terminal()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.CompletedWithWarning,
            ConversionStatus.CompletedWithWarning));

        Assert.Equal(6, statistics.Completed);
        Assert.Equal(2, statistics.CompletedWithWarnings);
        Assert.Equal(6, statistics.Terminal);
        Assert.Equal(100, statistics.ProgressPercentage);
    }

    [Fact]
    public void Unsupported_counts_as_terminal_but_not_completed()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Completed,
            ConversionStatus.Unsupported));

        Assert.Equal(5, statistics.Completed);
        Assert.Equal(1, statistics.Unsupported);
        Assert.Equal(6, statistics.Terminal);
        Assert.Equal(100, statistics.ProgressPercentage);
    }

    [Fact]
    public void Terminal_categories_are_not_double_counted()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(
            ConversionStatus.Completed,
            ConversionStatus.CompletedWithWarning,
            ConversionStatus.Skipped,
            ConversionStatus.Unsupported,
            ConversionStatus.Failed,
            ConversionStatus.Cancelled));

        Assert.Equal(6, statistics.Total);
        Assert.Equal(2, statistics.Completed);
        Assert.Equal(1, statistics.CompletedWithWarnings);
        Assert.Equal(1, statistics.Skipped);
        Assert.Equal(1, statistics.Unsupported);
        Assert.Equal(1, statistics.Failed);
        Assert.Equal(1, statistics.Cancelled);
        Assert.Equal(6, statistics.Terminal);
        Assert.Equal(100, statistics.ProgressPercentage);
    }

    [Fact]
    public void Empty_queue_does_not_divide_by_zero()
    {
        var statistics = BatchStatistics.FromJobs([]);

        Assert.Equal(0, statistics.Total);
        Assert.Equal(0, statistics.Terminal);
        Assert.Equal(0, statistics.ProgressPercentage);
    }

    [Fact]
    public void Completed_with_warning_is_terminal()
    {
        Assert.True(BatchStatistics.IsTerminal(ConversionStatus.CompletedWithWarning));
    }

    private static IReadOnlyList<ConversionJob> CreateJobs(params ConversionStatus[] statuses) =>
        statuses.Select((status, index) => new ConversionJob
        {
            SourcePath = Path.Combine(Path.GetTempPath(), $"image-{index}.jpg"),
            Status = status
        }).ToList();
}
