using CommunityToolkit.Mvvm.ComponentModel;
using SubtitleResync.Core;

namespace SubtitleResync.App;

public sealed partial class ReferencePointViewModel : ObservableObject
{
    public ReferencePointViewModel(string sourceTime, string targetTime)
    {
        SourceTime = sourceTime;
        TargetTime = targetTime;
    }

    [ObservableProperty]
    private string sourceTime;

    [ObservableProperty]
    private string targetTime;

    public bool TryCreatePoint(out TimeReferencePoint point)
    {
        point = default;
        if (!TimeText.TryParse(SourceTime, out var source) || !TimeText.TryParse(TargetTime, out var target))
        {
            return false;
        }

        point = new TimeReferencePoint(source, target);
        return true;
    }
}
