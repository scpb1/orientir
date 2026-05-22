namespace Orientir.Desktop.Services;

public interface IDialogService
{
    Task<bool> ConfirmAsync(string title, string message);

    Task ShowErrorAsync(string title, string message);
}
