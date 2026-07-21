using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ImageConverter.App.ViewModels;
using ImageConverter.Core.Selection;

namespace ImageConverter.App.Behaviors;

public static class DataGridSelectionBehavior
{
    private static readonly DependencyProperty AnchorIndexProperty = DependencyProperty.RegisterAttached(
        "AnchorIndex",
        typeof(int),
        typeof(DataGridSelectionBehavior),
        new PropertyMetadata(-1));

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(DataGridSelectionBehavior),
        new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        if (dependencyObject is not DataGrid grid)
        {
            return;
        }

        if ((bool)args.NewValue)
        {
            grid.PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
        }
        else
        {
            grid.PreviewMouseLeftButtonDown -= OnPreviewMouseLeftButtonDown;
            grid.ClearValue(AnchorIndexProperty);
        }
    }

    private static void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs args)
    {
        if (FindAncestor<ButtonBase>(args.OriginalSource as DependencyObject) is { } button && button is not CheckBox)
        {
            return;
        }

        if (sender is not DataGrid grid || FindAncestor<DataGridRow>(args.OriginalSource as DependencyObject) is not { } row ||
            row.Item is not FileItemViewModel item)
        {
            return;
        }

        var targetIndex = grid.Items.IndexOf(item);
        var anchorIndex = (int)grid.GetValue(AnchorIndexProperty);
        if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 && anchorIndex >= 0)
        {
            var items = grid.Items.Cast<object>().OfType<FileItemViewModel>().ToList();
            SelectionOperations.SelectInclusiveRange(items, anchorIndex, targetIndex, static (file, selected) => file.IsSelected = selected);
        }
        else
        {
            SelectionOperations.Toggle(item, static file => file.IsSelected, static (file, selected) => file.IsSelected = selected);
            grid.SetValue(AnchorIndexProperty, targetIndex);
        }

        args.Handled = true;
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
            {
                return match;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
