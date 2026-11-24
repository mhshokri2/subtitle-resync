using CommunityToolkit.Mvvm.ComponentModel;

namespace SubtitleResync.App;

public sealed partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string welcomeMessage = "Subtitle Resync";
}
