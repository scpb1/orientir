using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Sessions;
using Orientir.Desktop.Services;

namespace Orientir.Desktop.ViewModels;

public partial class TestCodeViewModel(
    IApiClient apiClient,
    IStudentSessionFlowService studentSessionFlowService) : ViewModelBase
{
    [ObservableProperty]
    private string testCode = string.Empty;

    [ObservableProperty]
    private string testName = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private int questionCount;

    [ObservableProperty]
    private string? eligibilityMessage;

    [ObservableProperty]
    private bool isTestFound;

    public bool HasEligibilityMessage => !string.IsNullOrWhiteSpace(EligibilityMessage);

    partial void OnTestCodeChanged(string value)
    {
        if (value != value.ToUpperInvariant())
        {
            TestCode = value.ToUpperInvariant();
            return;
        }

        EligibilityMessage = null;
        IsTestFound = false;
        TestName = string.Empty;
        Description = string.Empty;
        QuestionCount = 0;
        OnPropertyChanged(nameof(HasEligibilityMessage));
    }

    partial void OnEligibilityMessageChanged(string? value)
    {
        OnPropertyChanged(nameof(HasEligibilityMessage));
    }

    [RelayCommand]
    private void ClearCode()
    {
        TestCode = string.Empty;
        EligibilityMessage = null;
        IsTestFound = false;
        TestName = string.Empty;
        Description = string.Empty;
        QuestionCount = 0;
    }

    [RelayCommand]
    private void StartTest() =>
        _ = ExecuteAsync(StartTestAsync, "Проверяем код и подготавливаем тест...");

    private async Task StartTestAsync()
    {
        if (string.IsNullOrWhiteSpace(TestCode) || TestCode.Trim().Length < 6)
            throw new InvalidOperationException("Введите шестизначный код теста.");

        var lookup = await apiClient.GetAsync<SessionLookupResponse>(
            $"api/sessions/find?code={Uri.EscapeDataString(TestCode.Trim())}")
            ?? throw new InvalidOperationException("Сервер не вернул информацию о тесте.");

        if (!lookup.Eligible || lookup.TestId is null)
        {
            IsTestFound = false;
            EligibilityMessage = lookup.Reason switch
            {
                "age" => "К сожалению, этот тест сейчас недоступен по возрасту.",
                "gender" => "К сожалению, этот тест не подходит по полу.",
                _ => "Тест недоступен. Проверьте код и попробуйте ещё раз."
            };
            return;
        }

        TestName = lookup.TestName ?? "Тест";
        Description = lookup.Description ?? string.Empty;
        QuestionCount = lookup.QuestionCount ?? 0;
        IsTestFound = true;
        EligibilityMessage = null;

        var start = await apiClient.PostAsync<StartSessionRequest, StartSessionResponse>(
            "api/sessions/start",
            new StartSessionRequest(lookup.TestId.Value))
            ?? throw new InvalidOperationException("Не удалось начать сессию тестирования.");

        studentSessionFlowService.ShowTestTaking(start.SessionId);
    }
}
