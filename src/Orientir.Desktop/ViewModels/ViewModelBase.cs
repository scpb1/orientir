using CommunityToolkit.Mvvm.ComponentModel;

namespace Orientir.Desktop.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    private string? busyMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool IsIdle => !IsBusy;

    protected async Task ExecuteAsync(Func<Task> action, string? busyText = null)
    {
        IsBusy = true;
        BusyMessage = busyText;
        ErrorMessage = null;

        try
        {
            await action();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
            BusyMessage = null;
        }
    }
}
