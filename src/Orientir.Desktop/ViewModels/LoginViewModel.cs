using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Shared;
using Orientir.Desktop.Services;

namespace Orientir.Desktop.ViewModels;

public partial class LoginViewModel(
    IAuthService authService,
    INavigationService navigationService) : ViewModelBase
{
    [ObservableProperty]
    private string login = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Необходимо заполнить все поля.";
            return;
        }

        await ExecuteAsync(async () =>
        {
            var user = await authService.LoginAsync(Login, Password);

            switch (user.Role)
            {
                case UserRole.Psychologist:
                    navigationService.NavigateTo<PsychologistShellViewModel>();
                    break;
                case UserRole.Student:
                    navigationService.NavigateTo<StudentShellViewModel>();
                    break;
                default:
                    throw new InvalidOperationException("Неизвестная роль пользователя.");
            }
        }, "Выполняется вход...");
    }
}
