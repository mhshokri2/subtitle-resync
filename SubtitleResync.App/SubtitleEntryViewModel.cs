using CommunityToolkit.Mvvm.ComponentModel;
using SubtitleResync.Core;

namespace SubtitleResync.App;

public sealed partial class SubtitleEntryViewModel : ObservableObject
{
    public SubtitleEntryViewModel(SubtitleEntry original, SubtitleEntry adjusted)
    {
        Original = original;
        Update(adjusted);
    }

    public SubtitleEntry Original { get; }

    public int Index => Original.Index;

    public string Text => Original.Text;

    public string OriginalStart => TimeText.FormatTime(Original.Start);

    public string OriginalEnd => TimeText.FormatTime(Original.End);

    [ObservableProperty]
    private string adjustedStart = string.Empty;

    [ObservableProperty]
    private string adjustedEnd = string.Empty;

    [ObservableProperty]
    private bool isMatch;

    [ObservableProperty]
    private bool isCurrentMatch;

    public SubtitleEntry Adjusted { get; private set; } = null!;

    public void Update(SubtitleEntry adjusted)
    {
        Adjusted = adjusted;
        AdjustedStart = TimeText.FormatTime(adjusted.Start);
        AdjustedEnd = TimeText.FormatTime(adjusted.End);
    }
}
