using System.Windows;

namespace SubtitleResync.App;

public sealed class WpfUserDialogService : IUserDialogService
{
    public void ShowError(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
