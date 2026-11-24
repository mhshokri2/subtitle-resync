namespace SubtitleResync.App;

public interface IFileDialogService
{
    string? OpenSubtitleFile();

    string? SaveSubtitleFile(string? currentPath);
}
