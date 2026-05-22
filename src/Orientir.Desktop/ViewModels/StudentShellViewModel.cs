using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Services;

namespace Orientir.Desktop.ViewModels;

public partial class StudentShellViewModel : ViewModelBase
{
    private readonly IAuthService _authService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IStudentSessionFlowService _studentSessionFlowService;

    [ObservableProperty]
    private string shellTitle = "Выбор теста";

    [ObservableProperty]
    private ViewModelBase? currentContentViewModel;

    public StudentShellViewModel(
        IAuthService authService,
        INavigationService navigationService,
        IDialogService dialogService,
        IStudentSessionFlowService studentSessionFlowService)
    {
        _authService = authService;
        _navigationService = navigationService;
        _dialogService = dialogService;
        _studentSessionFlowService = studentSessionFlowService;

        _studentSessionFlowService.Navigated += (_, state) =>
        {
            ShellTitle = state.ShellTitle;
            CurrentContentViewModel = state.ViewModel;
        };

        _studentSessionFlowService.ShowCodeEntry();
    }

    [RelayCommand]
    private async Task Logout()
    {
        if (_studentSessionFlowService.IsSessionInProgress)
        {
            var confirmed = await _dialogService.ConfirmAsync(
                "Прервать прохождение теста",
                "Тест ещё не завершён. Если выйти сейчас, текущая сессия будет отменена. Продолжить?");

            if (!confirmed)
                return;

            await _studentSessionFlowService.CancelActiveSessionAsync();
        }

        _authService.Logout();
        _navigationService.NavigateTo<LoginViewModel>();
    }
}
