using Microsoft.Extensions.DependencyInjection;
using Orientir.Desktop.ViewModels;

namespace Orientir.Desktop.Services;

internal sealed class StudentSessionFlowService(
    IServiceProvider serviceProvider,
    IApiClient apiClient) : IStudentSessionFlowService
{
    public event EventHandler<StudentSessionFlowState>? Navigated;

    public ViewModelBase? CurrentViewModel { get; private set; }
    public string ShellTitle { get; private set; } = "Выбор теста";
    public int? ActiveSessionId { get; private set; }
    public bool IsSessionInProgress => ActiveSessionId.HasValue && CurrentViewModel is TestTakingViewModel;

    public void ShowCodeEntry()
    {
        ActiveSessionId = null;
        Navigate<TestCodeViewModel>(null, "Выбор теста");
    }

    public void ShowTestTaking(int sessionId)
    {
        ActiveSessionId = sessionId;
        Navigate<TestTakingViewModel>(sessionId, "Прохождение теста");
    }

    public void ShowFinished(object? parameter)
    {
        ActiveSessionId = null;
        Navigate<TestFinishedViewModel>(parameter, "Тест завершён");
    }

    public void SetShellTitle(string title)
    {
        ShellTitle = string.IsNullOrWhiteSpace(title) ? "Прохождение теста" : title;

        if (CurrentViewModel is not null)
            Navigated?.Invoke(this, new StudentSessionFlowState(CurrentViewModel, ShellTitle));
    }

    public async Task CancelActiveSessionAsync(CancellationToken ct = default)
    {
        if (ActiveSessionId is not int sessionId || sessionId <= 0)
            return;

        await apiClient.DeleteAsync($"api/sessions/{sessionId}", ct);
        ActiveSessionId = null;
    }

    private void Navigate<TViewModel>(object? parameter, string title)
        where TViewModel : ViewModelBase
    {
        var viewModel = serviceProvider.GetRequiredService<TViewModel>();

        if (viewModel is INavigationAware navigationAware)
            navigationAware.OnNavigatedTo(parameter);

        CurrentViewModel = viewModel;
        ShellTitle = title;
        Navigated?.Invoke(this, new StudentSessionFlowState(viewModel, ShellTitle));
    }
}
