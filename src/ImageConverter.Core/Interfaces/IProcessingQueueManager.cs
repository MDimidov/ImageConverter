using ImageConverter.Core.Models;

namespace ImageConverter.Core.Interfaces;

public interface IProcessingQueueManager
{
    IReadOnlyCollection<ConversionJob> Items { get; }

    FileImportResult AddOrUpdate(IEnumerable<ConversionJob> jobs);

    bool Remove(Guid jobId);

    void Clear();
}
