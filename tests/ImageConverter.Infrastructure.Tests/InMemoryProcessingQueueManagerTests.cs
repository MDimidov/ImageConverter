using FluentAssertions;
using ImageConverter.Core.Models;
using ImageConverter.Infrastructure.Queue;

namespace ImageConverter.Infrastructure.Tests;

public sealed class InMemoryProcessingQueueManagerTests
{
    [Fact]
    public void Prevents_duplicate_paths()
    {
        var queue = new InMemoryProcessingQueueManager();
        var first = new ConversionJob { SourcePath = @"C:\images\a.jpg" };
        var duplicate = new ConversionJob { SourcePath = @"C:\images\a.jpg" };

        var result = queue.AddOrUpdate([first, duplicate]);

        result.AddedJobs.Should().HaveCount(1);
        result.DuplicatePaths.Should().ContainSingle();
        queue.Items.Should().HaveCount(1);
    }
}
