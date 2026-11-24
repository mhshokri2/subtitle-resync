using Microsoft.Win32;
using System.IO;

namespace SubtitleResync.App;

public sealed class WpfFileDialogService : IFileDialogService
{
    public string? OpenSubtitleFile()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "SubRip subtitles (*.srt)|*.srt|All files (*.*)|*.*",
            DefaultExt = ".srt",
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveSubtitleFile(string? currentPath)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "SubRip subtitles (*.srt)|*.srt|All files (*.*)|*.*",
            DefaultExt = ".srt",
            AddExtension = true,
            FileName = string.IsNullOrWhiteSpace(currentPath) ? "subtitle-resynced.srt" : Path.GetFileName(currentPath),
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
