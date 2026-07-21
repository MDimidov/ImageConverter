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
            Filter = FileDialogFilterBuilder.Build()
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

    public string? PickJsonFile()
    {
        var dialog = new OpenFileDialog { CheckFileExists = true, Multiselect = false, Filter = "Image Converter presets (*.json)|*.json" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveJsonFile(string suggestedName)
    {
        var dialog = new SaveFileDialog { FileName = suggestedName, DefaultExt = ".json", Filter = "JSON (*.json)|*.json" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveCsvFile(string suggestedName)
    {
        var dialog = new SaveFileDialog { FileName = suggestedName, DefaultExt = ".csv", Filter = "CSV (*.csv)|*.csv" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
