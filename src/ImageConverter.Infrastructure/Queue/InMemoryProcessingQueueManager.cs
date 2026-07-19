using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;

namespace ImageConverter.Infrastructure.Queue;

public sealed class InMemoryProcessingQueueManager : IProcessingQueueManager
{
    private readonly Dictionary<string, ConversionJob> _items = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<ConversionJob> Items => _items.Values.ToList().AsReadOnly();

    public FileImportResult AddOrUpdate(IEnumerable<ConversionJob> jobs)
    {
        var added = new List<ConversionJob>();
        var duplicates = new List<string>();

        foreach (var job in jobs)
        {
            var key = Path.GetFullPath(job.SourcePath);
            if (_items.ContainsKey(key))
            {
                duplicates.Add(key);
                continue;
            }

            _items[key] = job;
            added.Add(job);
        }

        return new FileImportResult
        {
            AddedJobs = added,
            DuplicatePaths = duplicates
        };
    }

    public bool Remove(Guid jobId)
    {
        var item = _items.Values.FirstOrDefault(job => job.Id == jobId);
        return item is not null && _items.Remove(Path.GetFullPath(item.SourcePath));
    }

    public void Clear() => _items.Clear();
}
