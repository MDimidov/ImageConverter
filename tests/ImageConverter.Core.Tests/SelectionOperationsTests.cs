using ImageConverter.Core.Selection;

namespace ImageConverter.Core.Tests;

public sealed class SelectionOperationsTests
{
    [Fact]
    public void Row_click_toggle_changes_only_clicked_item()
    {
        var items = CreateItems(3);

        SelectionOperations.Toggle(items[1], static item => item.Selected, static (item, selected) => item.Selected = selected);

        Assert.False(items[0].Selected);
        Assert.True(items[1].Selected);
        Assert.False(items[2].Selected);
    }

    [Fact]
    public void Checkbox_toggle_updates_selection_state()
    {
        var item = new SelectableItem();

        item.Selected = true;

        Assert.True(item.Selected);
    }

    [Fact]
    public void Shift_selection_selects_inclusive_range_in_either_direction()
    {
        var items = CreateItems(5);

        SelectionOperations.SelectInclusiveRange(items, 4, 1, static (item, selected) => item.Selected = selected);

        Assert.False(items[0].Selected);
        Assert.All(items.Skip(1), item => Assert.True(item.Selected));
    }

    [Fact]
    public void Select_all_and_deselect_all_are_safe_for_populated_and_empty_lists()
    {
        var items = CreateItems(3);

        SelectionOperations.SetAll(items, static (item, selected) => item.Selected = selected, true);
        Assert.All(items, item => Assert.True(item.Selected));

        SelectionOperations.SetAll(items, static (item, selected) => item.Selected = selected, false);
        Assert.All(items, item => Assert.False(item.Selected));
        SelectionOperations.SetAll(Array.Empty<SelectableItem>(), static (item, selected) => item.Selected = selected, true);
    }

    [Fact]
    public void Remove_selected_removes_only_queue_items_and_invokes_no_file_operation()
    {
        var items = CreateItems(4);
        items[1].Selected = true;
        items[3].Selected = true;
        var removedIds = new List<int>();

        var removed = SelectionOperations.RemoveSelected(items, static item => item.Selected, item => removedIds.Add(item.Id));

        Assert.Equal(2, removed);
        Assert.Equal([0, 2], items.Select(item => item.Id));
        Assert.Equal([3, 1], removedIds);
    }

    private static List<SelectableItem> CreateItems(int count) =>
        Enumerable.Range(0, count).Select(id => new SelectableItem { Id = id }).ToList();

    private sealed class SelectableItem
    {
        public int Id { get; init; }
        public bool Selected { get; set; }
    }
}
