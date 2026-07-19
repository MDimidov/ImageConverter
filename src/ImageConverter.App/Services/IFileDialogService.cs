namespace ImageConverter.App.Services;

public interface IFileDialogService
{
    IReadOnlyList<string> PickFiles();

    string? PickFolder();

    string? PickJsonFile();

    string? SaveJsonFile(string suggestedName);

    string? SaveCsvFile(string suggestedName);
}
