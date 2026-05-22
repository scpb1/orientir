using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Common;
using Orientir.Desktop.Models.Results;
using Orientir.Desktop.Models.Students;
using Orientir.Desktop.Models.Tests;
using Orientir.Desktop.Services;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Media;

namespace Orientir.Desktop.ViewModels;

public partial class DashboardViewModel(
    IApiClient apiClient,
    IUiAssetService uiAssetService,
    INavigationService navigationService) : ViewModelBase, INavigationAware
{
    /// <summary>
    /// Новый экземпляр коллекции после загрузки — иначе привязки к <c>.Count</c> в WPF не обновляются при Clear/Add.
    /// </summary>
    [ObservableProperty]
    private ObservableCollection<StudentCardViewModel> riskZoneClasses = [];

    [ObservableProperty]
    private ObservableCollection<StudentCardViewModel> timingAnomalies = [];

    [ObservableProperty]
    private ObservableCollection<StudentCardViewModel> supportStudents = [];

    [ObservableProperty]
    private int unreviewedResultsCount;

    [ObservableProperty]
    private int activeTestsCount;

    [ObservableProperty]
    private int studentsCount;

    public void OnNavigatedTo(object? parameter)
    {
        Refresh();
    }

    [RelayCommand]
    private void Refresh() =>
        _ = ExecuteAsync(LoadAsync, "Загружается главная страница...");

    [RelayCommand]
    private void OpenFilteredResults(object? parameter)
    {
        if (parameter is PsychologistShellNavigationState state)
            navigationService.NavigateTo<PsychologistShellViewModel>(state);
    }

    [RelayCommand]
    private void OpenRecentResults() =>
        navigationService.NavigateTo<PsychologistShellViewModel>(new PsychologistShellNavigationState("results"));

    [RelayCommand]
    private void OpenSupportResult(object? parameter)
    {
        if (parameter is not int sessionId)
            return;

        navigationService.OpenPsychologistResultDetail(sessionId);
    }

    private async Task LoadAsync()
    {
        static async Task<(T? Data, Exception? Error)> Safe<T>(Func<Task<T?>> call)
        {
            try
            {
                return (await call(), null);
            }
            catch (Exception ex)
            {
                return (default, ex);
            }
        }

        var unreviewedTask = Safe(() => apiClient.GetAsync<UnreviewedResultCountResponse>("api/results/unreviewed-count"));
        var supportTask = Safe(() => apiClient.GetAsync<List<SupportNeededResultResponse>>("api/results/support-needed?onlyUnreviewed=true"));
        var riskZonesTask = Safe(() => apiClient.GetAsync<List<ClassRiskZoneResponse>>("api/results/risk-zones"));
        var timingTask = Safe(() => apiClient.GetAsync<List<TimingAnomalyResultResponse>>("api/results/timing-anomalies"));
        var testsTask = Safe(() => apiClient.GetAsync<List<TestListItemResponse>>("api/tests"));
        var studentsTask = Safe(() => apiClient.GetAsync<PagedResult<StudentListItemResponse>>("api/students"));

        await Task.WhenAll(unreviewedTask, supportTask, riskZonesTask, timingTask, testsTask, studentsTask);

        var (unreviewed, unreviewedErr) = await unreviewedTask;
        var (support, supportErr) = await supportTask;
        var (riskZones, riskZonesErr) = await riskZonesTask;
        var (timing, timingErr) = await timingTask;
        var (tests, testsErr) = await testsTask;
        var (students, studentsErr) = await studentsTask;

        var failures = new StringBuilder();
        void AppendFailure(string label, Exception? ex)
        {
            if (ex is null)
                return;

            if (failures.Length > 0)
                failures.AppendLine();

            failures.Append(label).Append(": ").Append(ex.Message);
        }

        AppendFailure("Новые результаты", unreviewedErr);
        AppendFailure("Нужна поддержка", supportErr);
        AppendFailure("Зоны риска", riskZonesErr);
        AppendFailure("Подозрительное время", timingErr);
        AppendFailure("Тесты", testsErr);
        AppendFailure("Учащиеся", studentsErr);

        ErrorMessage = failures.Length > 0 ? failures.ToString() : null;

        UnreviewedResultsCount = unreviewed?.Count ?? 0;
        ActiveTestsCount = tests?.Count ?? 0;
        StudentsCount = students?.TotalCount ?? 0;

        var riskCards = new List<StudentCardViewModel>();
        foreach (var item in riskZones ?? new List<ClassRiskZoneResponse>())
        {
            riskCards.Add(new StudentCardViewModel
            {
                FullName = $"Класс {item.ClassName}",
                Subtitle = item.TestName,
                Description =
                    $"{item.RiskPercent:0.#}% результатов с повышенным риском ({item.RiskSessions} из {item.TotalSessions})",
                ActionText = "Результаты",
                Priority = 0,
                AccentBrush = uiAssetService.GetPriorityBrush(0),
                Avatar = uiAssetService.GetIcon("StudentsIcon"),
                ActionCommand = OpenFilteredResultsCommand,
                ActionParameter = new PsychologistShellNavigationState(
                    "results",
                    null,
                    item.ClassName,
                    item.TestId,
                    false)
            });
        }

        RiskZoneClasses = new ObservableCollection<StudentCardViewModel>(riskCards);

        var timingCards = new List<StudentCardViewModel>();
        foreach (var item in timing ?? new List<TimingAnomalyResultResponse>())
        {
            var isMale = !item.StudentFullName.EndsWith('а') && !item.StudentFullName.EndsWith('А');

            timingCards.Add(new StudentCardViewModel
            {
                FullName = item.StudentFullName,
                Subtitle = item.ClassName,
                Description = string.IsNullOrWhiteSpace(item.WarningSummary)
                    ? $"{item.TestName} · подозрительное время ответов"
                    : item.WarningSummary,
                ActionText = "Детали",
                Priority = 2,
                AccentBrush = uiAssetService.GetPriorityBrush(2),
                Avatar = uiAssetService.GetStudentAvatar(isMale),
                ActionCommand = OpenSupportResultCommand,
                ActionParameter = item.SessionId
            });
        }

        TimingAnomalies = new ObservableCollection<StudentCardViewModel>(timingCards);

        var supportCards = new List<StudentCardViewModel>();
        foreach (var item in support ?? new List<SupportNeededResultResponse>())
        {
            var isMale = !item.StudentFullName.EndsWith('а') && !item.StudentFullName.EndsWith('А');

            supportCards.Add(new StudentCardViewModel
            {
                FullName = item.StudentFullName,
                Subtitle = item.ClassName,
                Description = item.TestName,
                ActionText = "Детали",
                Priority = item.Priority,
                AccentBrush = uiAssetService.GetPriorityBrush(item.Priority),
                Avatar = uiAssetService.GetStudentAvatar(isMale),
                ActionCommand = OpenSupportResultCommand,
                ActionParameter = item.SessionId
            });
        }

        SupportStudents = new ObservableCollection<StudentCardViewModel>(supportCards);
    }

    private Brush ResolveAccentBrush(SupportNeededResultResponse item)
    {
        if (string.IsNullOrWhiteSpace(item.Color))
            return uiAssetService.GetPriorityBrush(item.Priority);

        try
        {
            return (Brush)new BrushConverter().ConvertFromString(item.Color)!;
        }
        catch (FormatException)
        {
            return uiAssetService.GetPriorityBrush(item.Priority);
        }
        catch (NotSupportedException)
        {
            return uiAssetService.GetPriorityBrush(item.Priority);
        }
    }
}
