using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Orientir.Desktop.Models.Tests;
using Orientir.Desktop.Services;
using System.Collections.ObjectModel;
using System.IO;

namespace Orientir.Desktop.ViewModels;

public sealed partial class TestsViewModel(
    IApiClient apiClient,
    INavigationService navigationService,
    IDialogService dialogService,
    IUserFeedbackService userFeedbackService) : ViewModelBase, INavigationAware
{
    public ObservableCollection<TestListItemViewModel> Tests { get; } = [];

    [ObservableProperty]
    private string pageTitle = "Тесты";

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private int totalCount;

    public void OnNavigatedTo(object? parameter) => Refresh();

    [RelayCommand]
    private void Refresh() =>
        _ = ExecuteAsync(LoadAsync, "Загружается список тестов...");

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
        Refresh();
    }

    [RelayCommand]
    private async Task ImportTest()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            Title = "Выберите Excel-файл теста"
        };

        if (dialog.ShowDialog() != true)
            return;

        IsBusy = true;
        BusyMessage = "Импортируем тест из Excel...";
        ErrorMessage = null;

        try
        {
            await ImportTestAsync(dialog.FileName);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;

            await dialogService.ShowErrorAsync(
                "Ошибка импорта теста",
                ex.Message);
        }
        finally
        {
            IsBusy = false;
            BusyMessage = null;
        }
    }

    [RelayCommand]
    private async Task DownloadTemplate()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = "orientir-test-template.xlsx",
            Title = "Сохранить шаблон теста"
        };

        if (dialog.ShowDialog() != true)
            return;

        await ExecuteAsync(() => DownloadTemplateAsync(dialog.FileName), "Скачиваем шаблон теста...");
    }

    [RelayCommand]
    private void OpenTest(object? parameter)
    {
        if (parameter is not TestListItemViewModel test)
            return;

        navigationService.NavigateTo<TestDetailsViewModel>(test.Id);
    }

    [RelayCommand]
    private async Task DeleteTest(object? parameter)
    {
        if (parameter is not TestListItemViewModel test)
            return;

        var confirmed = await dialogService.ConfirmAsync(
            "Удаление теста",
            $"Удалить тест «{test.Name}»? Все связанные вопросы, сессии и результаты тоже будут удалены.");

        if (!confirmed)
            return;

        await ExecuteAsync(async () =>
        {
            await apiClient.DeleteAsync($"api/tests/{test.Id}");
            await LoadAsync();
            userFeedbackService.ShowSuccess($"Тест «{test.Name}» удалён.");
        }, "Удаляется тест...");
    }

    private async Task LoadAsync()
    {
        var path = "api/tests";

        if (!string.IsNullOrWhiteSpace(SearchText))
            path += $"?search={Uri.EscapeDataString(SearchText.Trim())}";

        var tests = await apiClient.GetAsync<IReadOnlyList<TestListItemResponse>>(path) ?? [];

        Tests.Clear();

        foreach (var test in tests)
        {
            Tests.Add(new TestListItemViewModel(
                test.Id,
                test.Name,
                test.Description,
                test.AccessCode,
                test.Mode,
                test.QuestionCount));
        }

        TotalCount = Tests.Count;
    }

    private async Task ImportTestAsync(string filePath)
    {
        var imported = await apiClient.PostFileAsync<TestDetailsResponse>("api/tests/import", filePath)
            ?? throw new InvalidOperationException("Backend не вернул карточку импортированного теста.");

        await LoadAsync();
        userFeedbackService.ShowSuccess($"Тест «{imported.Name}» успешно импортирован.");
        navigationService.NavigateTo<TestDetailsViewModel>(imported.Id);
    }

    private async Task DownloadTemplateAsync(string filePath)
    {
        var content = await apiClient.DownloadBytesAsync("api/tests/template");
        await File.WriteAllBytesAsync(filePath, content);

        userFeedbackService.ShowSuccess("Шаблон теста сохранён.");
    }
}

public sealed record TestListItemViewModel(
    int Id,
    string Name,
    string? Description,
    string AccessCode,
    TestMode Mode,
    int QuestionCount)
{
    public string ModeDisplay => Mode switch
    {
        TestMode.Simple => "Простой",
        _ => "Шкалы"
    };

    public string QuestionCountDisplay => GetQuestionsString(QuestionCount);

    private static string GetQuestionsString(int count)
    {
        int mod100 = count % 100;
        int mod10 = count % 10;

        if (mod100 >= 11 && mod100 <= 14)
            return $"{count} вопросов";

        return mod10 switch
        {
            1 => $"{count} вопрос",
            >= 2 and <= 4 => $"{count} вопроса",
            _ => $"{count} вопросов"
        };
    }
}
