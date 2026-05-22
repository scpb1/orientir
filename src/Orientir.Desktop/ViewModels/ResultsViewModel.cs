using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Orientir.Desktop.Models.Common;
using Orientir.Desktop.Models.Results;
using Orientir.Desktop.Models.Students;
using Orientir.Desktop.Models.Tests;
using Orientir.Desktop.Services;
using System.Collections.ObjectModel;
using System.Text;

namespace Orientir.Desktop.ViewModels;

public sealed partial class ResultsViewModel(
    IApiClient apiClient,
    IServiceProvider serviceProvider) : ViewModelBase, INavigationAware, IResultDetailsHost
{
    public ObservableCollection<ResultListItemViewModel> Results { get; } = [];
    public ObservableCollection<TestLookupOption> AvailableTests { get; } = [];
    public IReadOnlyList<GenderOption> GenderOptions { get; } = GenderOption.CreateDefault();
    public IReadOnlyList<ResultSortOption> SortOptions { get; } = ResultSortOption.CreateDefault();

    [ObservableProperty]
    private string pageTitle = "Последние результаты";

    [ObservableProperty]
    private string classFilter = string.Empty;

    [ObservableProperty]
    private string ageFromText = string.Empty;

    [ObservableProperty]
    private string ageToText = string.Empty;

    [ObservableProperty]
    private GenderOption? selectedGender = GenderOption.CreateDefault().First();

    [ObservableProperty]
    private ResultSortOption? selectedSort = ResultSortOption.CreateDefault().First();

    [ObservableProperty]
    private TestLookupOption? selectedTest;

    [ObservableProperty]
    private bool onlyUnreviewed = true;

    [ObservableProperty]
    private int totalCount;

    [ObservableProperty]
    private ResultDetailsViewModel? resultDetail;

    private int? _pendingResultsInitialTestId;

    public bool HasResultDetail => ResultDetail is not null;

    public bool ShowResultsChrome => ResultDetail is null;

    partial void OnResultDetailChanged(ResultDetailsViewModel? value)
    {
        OnPropertyChanged(nameof(HasResultDetail));
        OnPropertyChanged(nameof(ShowResultsChrome));
    }

    public void ReturnToResultsList() => ResultDetail = null;

    /// <summary>Открыть карточку результата поверх списка (остаёмся в кабинете психолога).</summary>
    public void OpenResultBySessionId(int sessionId)
    {
        var vm = serviceProvider.GetRequiredService<ResultDetailsViewModel>();
        vm.DetailHost = this;
        if (vm is INavigationAware na)
            na.OnNavigatedTo(sessionId);

        ResultDetail = vm;
    }

    public void OnNavigatedTo(object? parameter)
    {
        ResultDetail = null;
        _pendingResultsInitialTestId = null;

        if (parameter is PsychologistShellNavigationState state)
        {
            if (!string.IsNullOrWhiteSpace(state.ResultsInitialClassFilter))
                ClassFilter = state.ResultsInitialClassFilter.Trim();

            if (state.ResultsInitialTestId is > 0)
                _pendingResultsInitialTestId = state.ResultsInitialTestId;

            if (state.ResultsOnlyUnreviewed.HasValue)
                OnlyUnreviewed = state.ResultsOnlyUnreviewed.Value;
        }

        Refresh();
    }

    [RelayCommand]
    private void Refresh() =>
        _ = ExecuteAsync(LoadAsync, "Загружаются результаты тестирования...");

    [RelayCommand]
    private void ClearFilters()
    {
        ClassFilter = string.Empty;
        AgeFromText = string.Empty;
        AgeToText = string.Empty;
        SelectedGender = GenderOptions.First();
        SelectedSort = SortOptions.First();
        SelectedTest = AvailableTests.FirstOrDefault();
        OnlyUnreviewed = true;
        Refresh();
    }

    [RelayCommand]
    private void ShowUnreviewed()
    {
        OnlyUnreviewed = true;
        Refresh();
    }

    [RelayCommand]
    private void OpenResult(object? parameter)
    {
        if (parameter is not ResultListItemViewModel result)
            return;

        OpenResultBySessionId(result.SessionId);
    }

    private async Task LoadAsync()
    {
        await EnsureTestsLoadedAsync();

        var result = await apiClient.GetAsync<PagedResult<ResultListItemResponse>>(BuildResultsPath());

        Results.Clear();

        foreach (var item in result?.Items ?? [])
        {
            Results.Add(new ResultListItemViewModel(
                item.SessionId,
                item.TestId,
                item.TestName,
                item.StudentId,
                item.StudentFullName,
                item.ClassName,
                item.Age,
                item.Gender,
                item.FinishedAt,
                item.IsChecked));
        }

        TotalCount = result?.TotalCount ?? 0;
    }

    private async Task EnsureTestsLoadedAsync()
    {
        if (AvailableTests.Count > 0)
            return;

        AvailableTests.Add(new TestLookupOption(0, "Все тесты"));

        var tests = await apiClient.GetAsync<IReadOnlyList<TestListItemResponse>>("api/tests") ?? [];

        foreach (var test in tests.OrderBy(x => x.Name))
            AvailableTests.Add(new TestLookupOption(test.Id, test.Name));

        SelectedTest = AvailableTests.FirstOrDefault();

        if (_pendingResultsInitialTestId is > 0)
        {
            var match = AvailableTests.FirstOrDefault(t => t.Id == _pendingResultsInitialTestId.Value);
            if (match is not null)
                SelectedTest = match;

            _pendingResultsInitialTestId = null;
        }
    }

    private string BuildResultsPath()
    {
        var query = new List<string>();

        if (!string.IsNullOrWhiteSpace(ClassFilter))
            query.Add($"classFilter={Uri.EscapeDataString(ClassFilter.Trim())}");

        if (SelectedGender is { Value: not Gender.Any })
            query.Add($"gender={SelectedGender.Value}");

        if (SelectedTest is { Id: > 0 })
            query.Add($"testId={SelectedTest.Id}");

        if (int.TryParse(AgeFromText, out var ageFrom))
            query.Add($"ageFrom={ageFrom}");

        if (int.TryParse(AgeToText, out var ageTo))
            query.Add($"ageTo={ageTo}");

        if (OnlyUnreviewed)
            query.Add("onlyUnreviewed=true");

        query.Add($"sortBy={SelectedSort?.Value ?? ResultSortBy.NewFirst}");

        var builder = new StringBuilder("api/results");

        if (query.Count > 0)
            builder.Append('?').Append(string.Join('&', query));

        return builder.ToString();
    }
}

public sealed record ResultListItemViewModel(
    int SessionId,
    int TestId,
    string TestName,
    int StudentId,
    string StudentFullName,
    string ClassName,
    int Age,
    Gender Gender,
    DateTime FinishedAt,
    bool IsChecked)
{
    public string GenderDisplay => Gender switch
    {
        Gender.Male => "М",
        Gender.Female => "Ж",
        _ => "—"
    };

    public string StatusDisplay => IsChecked ? "Проверено" : "Не проверено";
    public string FinishedAtDisplay => FinishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
}

public sealed record ResultSortOption(string Title, ResultSortBy Value)
{
    public static IReadOnlyList<ResultSortOption> CreateDefault() =>
    [
        new("Сначала новые", ResultSortBy.NewFirst),
        new("Сначала старые", ResultSortBy.OldFirst),
        new("Класс: по возрастанию", ResultSortBy.ClassAsc),
        new("Класс: по убыванию", ResultSortBy.ClassDesc),
        new("Возраст: по возрастанию", ResultSortBy.AgeAsc),
        new("Возраст: по убыванию", ResultSortBy.AgeDesc)
    ];
}

public sealed record TestLookupOption(int Id, string Name);
