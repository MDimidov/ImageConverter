using System.Windows;
using System.Windows.Input;

namespace ImageConverter.App.Behaviors;

public static class FileDropBehavior
{
    public static readonly DependencyProperty DropCommandProperty =
        DependencyProperty.RegisterAttached(
            "DropCommand",
            typeof(ICommand),
            typeof(FileDropBehavior),
            new PropertyMetadata(null, OnDropCommandChanged));

    public static ICommand? GetDropCommand(DependencyObject obj) => (ICommand?)obj.GetValue(DropCommandProperty);

    public static void SetDropCommand(DependencyObject obj, ICommand? value) => obj.SetValue(DropCommandProperty, value);

    private static void OnDropCommandChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is not UIElement element)
        {
            return;
        }

        element.AllowDrop = true;
        element.PreviewDragOver -= OnPreviewDragOver;
        element.Drop -= OnDrop;

        if (e.NewValue is ICommand)
        {
            element.PreviewDragOver += OnPreviewDragOver;
            element.Drop += OnDrop;
        }
    }

    private static void OnPreviewDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private static void OnDrop(object sender, DragEventArgs e)
    {
        if (sender is not DependencyObject dependencyObject)
        {
            return;
        }

        var command = GetDropCommand(dependencyObject);
        var files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (command?.CanExecute(files) == true)
        {
            command.Execute(files);
        }
    }
}
