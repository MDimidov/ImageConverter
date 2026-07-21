namespace ImageConverter.Core.Selection;

public static class SelectionOperations
{
    public static void Toggle<T>(T item, Func<T, bool> isSelected, Action<T, bool> setSelected)
    {
        ArgumentNullException.ThrowIfNull(isSelected);
        ArgumentNullException.ThrowIfNull(setSelected);
        setSelected(item, !isSelected(item));
    }

    public static void SetAll<T>(IEnumerable<T> items, Action<T, bool> setSelected, bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(setSelected);

        foreach (var item in items)
        {
            setSelected(item, isSelected);
        }
    }

    public static void SelectInclusiveRange<T>(
        IReadOnlyList<T> items,
        int anchorIndex,
        int targetIndex,
        Action<T, bool> setSelected)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(setSelected);

        if (anchorIndex < 0 || anchorIndex >= items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(anchorIndex));
        }

        if (targetIndex < 0 || targetIndex >= items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(targetIndex));
        }

        var first = Math.Min(anchorIndex, targetIndex);
        var last = Math.Max(anchorIndex, targetIndex);
        for (var index = first; index <= last; index++)
        {
            setSelected(items[index], true);
        }
    }

    public static int RemoveSelected<T>(
        IList<T> items,
        Func<T, bool> isSelected,
        Action<T>? beforeRemove = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(isSelected);

        var removed = 0;
        for (var index = items.Count - 1; index >= 0; index--)
        {
            var item = items[index];
            if (!isSelected(item))
            {
                continue;
            }

            beforeRemove?.Invoke(item);
            items.RemoveAt(index);
            removed++;
        }

        return removed;
    }
}
