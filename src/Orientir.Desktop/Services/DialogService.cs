using Orientir.Desktop.Views;
using System.Windows;

namespace Orientir.Desktop.Services;

internal sealed class DialogService : IDialogService
{
    public Task<bool> ConfirmAsync(string title, string message)
    {
        var dialog = new ConfirmDialog(title, message)
        {
            Owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive)
                ?? System.Windows.Application.Current.MainWindow
        };

        var result = dialog.ShowDialog() == true;
        return Task.FromResult(result);
    }

    public Task ShowErrorAsync(string title, string message)
    {
        var owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive)
            ?? System.Windows.Application.Current.MainWindow;

        MessageBox.Show(
            owner,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        return Task.CompletedTask;
    }
}
