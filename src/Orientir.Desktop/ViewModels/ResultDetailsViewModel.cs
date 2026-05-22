using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Results;
using Orientir.Desktop.Models.Students;
using Orientir.Desktop.Services;
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace Orientir.Desktop.ViewModels;

public sealed partial class ResultDetailsViewModel(
    IApiClient apiClient,
    INavigationService navigationService,
    IUserFeedbackService userFeedbackService) : ViewModelBase, INavigationAware
{
    /// <summary>Если задан, «Назад» и «Ко всем результатам» возвращают к списку внутри раздела.</summary>
    public IResultDetailsHost? DetailHost { get; set; }
    public ObservableCollection<ResultScaleViewModel> Scales { get; } = [];

    private int _sessionId;

    [ObservableProperty]
    private string pageTitle = "Результат ученика";

    [ObservableProperty]
    private string testName = string.Empty;

    [ObservableProperty]
    private string studentFullName = string.Empty;

    [ObservableProperty]
    private string className = string.Empty;

    [ObservableProperty]
    private string genderDisplay = string.Empty;

    [ObservableProperty]
    private int age;

    [ObservableProperty]
    private string startedAtDisplay = string.Empty;

    [ObservableProperty]
    private string finishedAtDisplay = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CheckedStatusText))]
    private bool isChecked;

    [ObservableProperty]
    private bool isPotentiallyUnreliable;

    [ObservableProperty]
    private string? unreliabilityWarning;

    public bool HasScales => Scales.Count > 0;

    public string CheckedStatusText => IsChecked ? "Проверено психологом" : "Ожидает проверки";

    public string ScaleCountDisplay => $"Шкал в результате: {Scales.Count}";

    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is not int sessionId || sessionId <= 0)
            return;

        _sessionId = sessionId;
        Refresh();
    }

    [RelayCommand]
    private void Refresh() =>
        _ = ExecuteAsync(LoadAsync, "Загружается детальный результат...");

    [RelayCommand]
    private void GoBack()
    {
        if (DetailHost is not null)
        {
            DetailHost.ReturnToResultsList();
            return;
        }

        if (navigationService.CanGoBack)
        {
            navigationService.GoBack();
            return;
        }

        navigationService.NavigateTo<PsychologistShellViewModel>(new PsychologistShellNavigationState("results"));
    }

    [RelayCommand]
    private void OpenAllResults()
    {
        if (DetailHost is not null)
        {
            DetailHost.ReturnToResultsList();
            return;
        }

        navigationService.NavigateTo<PsychologistShellViewModel>(new PsychologistShellNavigationState("results"));
    }

    [RelayCommand]
    private void ToggleChecked() =>
        _ = ExecuteAsync(UpdateCheckedAsync, "Сохраняется отметка проверки...");

    private async Task LoadAsync()
    {
        var result = await apiClient.GetAsync<ResultDetailsResponse>($"api/results/{_sessionId}")
            ?? throw new InvalidOperationException("Карточка результата не была получена от backend.");

        PageTitle = $"Результат: {result.Student.FullName}";
        TestName = result.TestName;
        StudentFullName = result.Student.FullName;
        ClassName = result.Student.ClassName;
        GenderDisplay = result.Student.Gender switch
        {
            Gender.Male => "Мальчик",
            Gender.Female => "Девочка",
            _ => "Не указан"
        };
        Age = result.Student.Age;
        StartedAtDisplay = result.StartedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        FinishedAtDisplay = result.FinishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        IsChecked = result.IsChecked;
        IsPotentiallyUnreliable = result.IsPotentiallyUnreliable;
        UnreliabilityWarning = result.UnreliabilityWarning;

        Scales.Clear();

        foreach (var scale in result.Scales)
        {
            var bands = scale.ScoreBands ?? Array.Empty<ResultScoreBandResponse>();
            decimal axisMin = 0;
            decimal axisMax = 0;
            if (bands.Count > 0)
            {
                axisMin = bands.Min(b => b.Low);
                axisMax = bands.Max(b => b.High);
            }

            var span = axisMax - axisMin;
            var showScoreBar = bands.Count > 0 && span > 0;
            double fillPercent = 0;
            if (showScoreBar)
            {
                fillPercent = (double)((scale.ActualScore - axisMin) / span * 100m);
                if (double.IsNaN(fillPercent) || double.IsInfinity(fillPercent))
                    fillPercent = 0;
                fillPercent = Math.Clamp(fillPercent, 0d, 100d);
            }

            var zonesLegend = bands.Count == 0
                ? string.Empty
                : string.Join("   |   ", bands.Select(b => b.Label.Trim()).Where(s => s.Length > 0));

            var pointsDisplay = $"{scale.ActualScore.ToString("0.##")} баллов";

            Scales.Add(new ResultScaleViewModel(
                scale.CheckNumber,
                scale.CheckName,
                scale.ScaleDisplayName,
                scale.ShowInResult,
                scale.ActualScore,
                scale.Interpretation,
                scale.Priority,
                scale.Color,
                CreateAccentBrush(scale.Color, scale.Priority),
                scale.Questions.Select(question => new ResultQuestionViewModel(
                    question.Number,
                    question.Text,
                    question.Answer,
                    question.Score,
                    question.Warning)).ToList(),
                showScoreBar,
                fillPercent,
                zonesLegend,
                pointsDisplay));
        }

        OnPropertyChanged(nameof(HasScales));
        OnPropertyChanged(nameof(ScaleCountDisplay));
    }

    private async Task UpdateCheckedAsync()
    {
        var response = await apiClient.PatchAsync<SetResultCheckedRequest, ResultCheckedResponse>(
            $"api/results/{_sessionId}/checked",
            new SetResultCheckedRequest(IsChecked));

        IsChecked = response?.IsChecked ?? IsChecked;
        userFeedbackService.ShowSuccess(IsChecked
            ? "Результат отмечен как проверенный."
            : "Отметка проверки снята.");
    }

    private static Brush CreateAccentBrush(string? interpretationColorHex, int? priority)
    {
        if (!string.IsNullOrWhiteSpace(interpretationColorHex))
        {
            try
            {
                return (Brush)new BrushConverter().ConvertFromString(interpretationColorHex)!;
            }
            catch (FormatException)
            {
            }
            catch (NotSupportedException)
            {
            }
        }

        var hex = priority switch
        {
            1 => "#64B5F6",
            2 => "#FFB74D",
            3 => "#E57373",
            _ => "#9E9E9E"
        };

        return (Brush)new BrushConverter().ConvertFromString(hex)!;
    }
}

public sealed record ResultScaleViewModel(
    int CheckNumber,
    string CheckName,
    string ScaleDisplayName,
    bool ShowInResult,
    decimal ActualScore,
    string? Interpretation,
    int? Priority,
    string? Color,
    Brush AccentBrush,
    IReadOnlyList<ResultQuestionViewModel> Questions,
    bool ShowScoreBar,
    double ScoreFillPercent,
    string ZonesLegend,
    string PointsDisplay)
{
    public string Header =>
        string.IsNullOrWhiteSpace(ScaleDisplayName) ? CheckName : ScaleDisplayName;
    public string ScoreDisplay => ActualScore.ToString("0.##");
    public string PriorityDisplay => Priority is > 0 ? $"Приоритет: {Priority}" : "Приоритет не задан";
    public bool HasInterpretation => !string.IsNullOrWhiteSpace(Interpretation);
    public bool HasQuestions => Questions.Count > 0;
    public string VisibilityDisplay => ShowInResult ? "Показывается в результате" : "Служебная проверка";
    public bool HideScoreBar => !ShowScoreBar;
    public bool HasZonesLegend => !string.IsNullOrWhiteSpace(ZonesLegend);
}

public sealed record ResultQuestionViewModel(
    int Number,
    string Text,
    string Answer,
    decimal? Score,
    string? Warning)
{
    public string ScoreDisplay => Score is null ? "—" : Score.Value.ToString("0.##");
    public bool HasWarning => !string.IsNullOrWhiteSpace(Warning);
}
