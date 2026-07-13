namespace ImageConverter.App.Services;

public interface IFileDialogService
{
    IReadOnlyList<string> PickFiles();

    string? PickFolder();
}
