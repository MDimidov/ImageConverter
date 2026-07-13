using Microsoft.Win32;

namespace ImageConverter.App.Services;

public sealed class FileDialogService : IFileDialogService
{
    public IReadOnlyList<string> PickFiles()
    {
        var dialog = new OpenFileDialog
        {
            CheckFileExists = true,
            Multiselect = true,
            Filter = "Image files|*.jpg;*.jpeg;*.png;*.webp;*.tif;*.tiff;*.gif|All files|*.*"
        };

        return dialog.ShowDialog() == true ? dialog.FileNames : [];
    }

    public string? PickFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
