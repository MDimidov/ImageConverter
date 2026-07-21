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

    [Fact]
    public void Eight_completed_and_two_failed_finish_at_one_hundred_percent()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(
            ConversionStatus.Completed, ConversionStatus.Completed, ConversionStatus.Completed, ConversionStatus.Completed,
            ConversionStatus.Completed, ConversionStatus.Completed, ConversionStatus.Completed, ConversionStatus.Completed,
            ConversionStatus.Failed, ConversionStatus.Failed));

        Assert.Equal(8, statistics.Completed);
        Assert.Equal(2, statistics.Failed);
        Assert.Equal(10, statistics.Terminal);
        Assert.Equal(100, statistics.ProgressPercentage);
        Assert.Equal(BatchVisualState.PartiallyFailed, statistics.VisualState);
    }

    [Fact]
    public void All_failed_batch_has_failed_visual_state()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(ConversionStatus.Failed, ConversionStatus.Failed));
        Assert.Equal(100, statistics.ProgressPercentage);
        Assert.Equal(BatchVisualState.Failed, statistics.VisualState);
    }

    [Fact]
    public void Successful_batch_has_success_visual_state()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(ConversionStatus.Completed, ConversionStatus.CompletedWithWarning));
        Assert.Equal(BatchVisualState.Successful, statistics.VisualState);
    }

    [Fact]
    public void Active_item_keeps_batch_in_progress()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(ConversionStatus.Completed, ConversionStatus.Reading));
        Assert.Equal(50, statistics.ProgressPercentage);
        Assert.Equal(BatchVisualState.InProgress, statistics.VisualState);
    }

    [Theory]
    [InlineData(ConversionStatus.Cancelled)]
    [InlineData(ConversionStatus.Unsupported)]
    public void Non_successful_terminal_item_makes_mixed_batch_yellow(ConversionStatus status)
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(ConversionStatus.Completed, status));
        Assert.Equal(100, statistics.ProgressPercentage);
        Assert.Equal(BatchVisualState.PartiallyFailed, statistics.VisualState);
    }

    [Fact]
    public void Fully_cancelled_batch_uses_failed_visual_state()
    {
        var statistics = BatchStatistics.FromJobs(CreateJobs(ConversionStatus.Cancelled, ConversionStatus.Cancelled));
        Assert.Equal(BatchVisualState.Failed, statistics.VisualState);
    }

    private static IReadOnlyList<ConversionJob> CreateJobs(params ConversionStatus[] statuses) =>
        statuses.Select((status, index) => new ConversionJob
        {
            SourcePath = Path.Combine(Path.GetTempPath(), $"image-{index}.jpg"),
            Status = status
        }).ToList();
}
