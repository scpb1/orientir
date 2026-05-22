using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Services;

namespace Orientir.Desktop.ViewModels;

public sealed partial class SettingsViewModel(
    IAuthService authService,
    INavigationService navigationService) : ViewModelBase, INavigationAware
{
    [ObservableProperty]
    private string pageTitle = "Настройки и профиль";

    [ObservableProperty]
    private string fullName = string.Empty;

    [ObservableProperty]
    private string role = string.Empty;

    public void OnNavigatedTo(object? parameter)
    {
        FullName = authService.CurrentUser?.FullName ?? "Пользователь";
        Role = authService.CurrentUser?.Role.ToString() ?? "Неизвестно";
    }

    [RelayCommand]
    private void Logout()
    {
        authService.Logout();
        navigationService.NavigateTo<LoginViewModel>();
    }
}
