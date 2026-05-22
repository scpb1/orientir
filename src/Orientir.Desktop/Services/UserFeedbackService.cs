using CommunityToolkit.Mvvm.ComponentModel;
using System.Threading;
using System.Windows;

namespace Orientir.Desktop.Services;

public sealed partial class UserFeedbackService : ObservableObject, IUserFeedbackService
{
    private readonly TimeSpan _displayDuration = TimeSpan.FromSeconds(4);
    private CancellationTokenSource? _successCts;

    [ObservableProperty]
    private string? successMessage;

    public void ShowSuccess(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        SetSuccessMessage(message);

        _successCts?.Cancel();
        _successCts?.Dispose();
        _successCts = new CancellationTokenSource();

        _ = ClearSuccessLaterAsync(_successCts.Token);
    }

    public void ClearSuccess()
    {
        _successCts?.Cancel();
        _successCts?.Dispose();
        _successCts = null;
        SetSuccessMessage(null);
    }

    private async Task ClearSuccessLaterAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(_displayDuration, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!cancellationToken.IsCancellationRequested)
            SetSuccessMessage(null);
    }

    private void SetSuccessMessage(string? message)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;

        if (dispatcher is null || dispatcher.CheckAccess())
        {
            SuccessMessage = message;
            return;
        }

        dispatcher.Invoke(() => SuccessMessage = message);
    }
}
