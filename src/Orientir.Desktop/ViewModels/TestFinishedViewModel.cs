using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Sessions;
using Orientir.Desktop.Services;

namespace Orientir.Desktop.ViewModels;

public sealed partial class TestFinishedViewModel(
    IStudentSessionFlowService studentSessionFlowService,
    INavigationService navigationService) : ViewModelBase, INavigationAware
{
    [ObservableProperty]
    private string title = "Спасибо за пройденный тест!";

    [ObservableProperty]
    private string subtitle = "Результат уже отправлен психологу и будет доступен ему в кабинете.";

    [ObservableProperty]
    private string completedAtDisplay = string.Empty;

    [ObservableProperty]
    private string testName = string.Empty;

    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is not TestFinishedState state)
            return;

        TestName = state.TestName;
        CompletedAtDisplay = state.FinishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        Subtitle = $"Тест «{state.TestName}» завершён. Результат отправлен психологу.";
    }

    [RelayCommand]
    private void GoHome() => navigationService.NavigateTo<LoginViewModel>();

    [RelayCommand]
    private void TakeAnotherTest() => studentSessionFlowService.ShowCodeEntry();
}
