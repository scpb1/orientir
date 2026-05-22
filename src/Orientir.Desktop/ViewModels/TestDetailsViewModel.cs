using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Tests;
using Orientir.Desktop.Services;
using System.Collections.ObjectModel;

namespace Orientir.Desktop.ViewModels;

public sealed partial class TestDetailsViewModel(
    IApiClient apiClient,
    INavigationService navigationService,
    IDialogService dialogService,
    IUserFeedbackService userFeedbackService) : ViewModelBase, INavigationAware
{
    public ObservableCollection<TestQuestionViewModel> Questions { get; } = [];

    [ObservableProperty]
    private int testId;

    [ObservableProperty]
    private string pageTitle = "Карточка теста";

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private string accessCode = string.Empty;

    [ObservableProperty]
    private string modeDisplay = string.Empty;

    [ObservableProperty]
    private string ageRangeDisplay = string.Empty;

    [ObservableProperty]
    private string genderDisplay = string.Empty;

    [ObservableProperty]
    private string timeDisplay = string.Empty;

    [ObservableProperty]
    private int questionCount;

    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is not int testId)
            return;

        TestId = testId;
        Refresh();
    }

    [RelayCommand]
    private void BackToTests() => navigationService.NavigateTo<PsychologistShellViewModel>(new PsychologistShellNavigationState("tests"));

    [RelayCommand]
    private void Refresh() => _ = ExecuteAsync(LoadAsync, "Загружается тест...");

    [RelayCommand]
    private void Save() => _ = ExecuteAsync(SaveAsync, "Сохраняются изменения теста...");

    [RelayCommand]
    private async Task DeleteTest()
    {
        var confirmed = await dialogService.ConfirmAsync(
            "Удаление теста",
            $"Удалить тест «{Name}»? Все связанные вопросы, сессии и результаты тоже будут удалены.");

        if (!confirmed)
            return;

        await ExecuteAsync(async () =>
        {
            await apiClient.DeleteAsync($"api/tests/{TestId}");
            userFeedbackService.ShowSuccess($"Тест «{Name}» удалён.");
            navigationService.NavigateTo<PsychologistShellViewModel>(new PsychologistShellNavigationState("tests"));
        }, "Удаляется тест...");
    }

    private async Task LoadAsync()
    {
        var detailsTask = apiClient.GetAsync<TestDetailsResponse>($"api/tests/{TestId}");
        var questionsTask = apiClient.GetAsync<IReadOnlyList<TestQuestionResponse>>($"api/tests/{TestId}/questions");

        await Task.WhenAll(detailsTask, questionsTask);

        var details = detailsTask.Result ?? throw new InvalidOperationException("Карточка теста не была получена от backend.");

        PageTitle = $"Тест: {details.Name}";
        Name = details.Name;
        Description = details.Description ?? string.Empty;
        AccessCode = details.AccessCode;
        ModeDisplay = details.Mode switch
        {
            TestMode.Simple => "Простой",
            _ => "Шкалы"
        };
        AgeRangeDisplay = $"{details.MinAge} - {details.MaxAge}";
        GenderDisplay = details.Gender switch
        {
            TestGender.Male => "Только мальчики",
            TestGender.Female => "Только девочки",
            _ => "Любой пол"
        };
        TimeDisplay = details.TimePerQuestion is null ? "Без лимита" : $"{details.TimePerQuestion} сек.";
        QuestionCount = details.QuestionCount;

        Questions.Clear();

        foreach (var question in questionsTask.Result ?? [])
        {
            Questions.Add(new TestQuestionViewModel(
                question.Number,
                question.Text,
                question.Direction == QuestionDirection.Negative ? "Отрицательная" : "Положительная",
                question.ScaleCodes.Count == 0 ? "—" : string.Join(", ", question.ScaleCodes)));
        }
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new InvalidOperationException("Укажите название теста.");

        var updated = await apiClient.PutAsync<UpdateTestRequest, TestDetailsResponse>(
            $"api/tests/{TestId}",
            new UpdateTestRequest(Name.Trim(), string.IsNullOrWhiteSpace(Description) ? null : Description.Trim()));

        if (updated is null)
            throw new InvalidOperationException("Backend не вернул результат обновления теста.");

        userFeedbackService.ShowSuccess("Изменения теста сохранены.");
        await LoadAsync();
    }
}

public sealed record TestQuestionViewModel(
    int Number,
    string Text,
    string DirectionDisplay,
    string ScaleCodesDisplay);
