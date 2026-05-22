using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Sessions;
using Orientir.Desktop.Services;
using System.Collections.ObjectModel;
using System.Threading;
using System.Windows.Threading;

namespace Orientir.Desktop.ViewModels;

public sealed partial class TestTakingViewModel(
    IApiClient apiClient,
    IStudentSessionFlowService studentSessionFlowService,
    IDialogService dialogService) : ViewModelBase, INavigationAware
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private DateTime _questionShownAtUtc;
    private int _sessionId;

    /// <summary>Исключает параллельные «Дальше» (двойной клик + таймер), пока идёт сохранение или finish.</summary>
    private int _moveNextExclusive;

    public ObservableCollection<SessionOptionViewModel> Options { get; } = [];

    [ObservableProperty]
    private string testName = string.Empty;

    [ObservableProperty]
    private string questionText = string.Empty;

    [ObservableProperty]
    private int questionNumber;

    [ObservableProperty]
    private int questionCount;

    [ObservableProperty]
    private int? timeLimitSec;

    [ObservableProperty]
    private int timeRemainingSec;

    [ObservableProperty]
    private SessionOptionViewModel? selectedOption;

    public bool HasSelectedOption => SelectedOption is not null;
    public bool CanGoBack => QuestionNumber > 1;
    public string ProgressText => $"Вопрос {QuestionNumber} из {QuestionCount}";

    partial void OnSelectedOptionChanged(SessionOptionViewModel? value)
    {
        OnPropertyChanged(nameof(HasSelectedOption));
    }

    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is not int sessionId || sessionId <= 0)
            return;

        _sessionId = sessionId;
        _timer.Tick -= TimerOnTick;
        _timer.Tick += TimerOnTick;
        _ = ExecuteAsync(() => LoadQuestionAsync(1), "Открываем первый вопрос...");
    }

    [RelayCommand]
    private void Refresh() =>
        _ = ExecuteAsync(() => LoadQuestionAsync(QuestionNumber <= 0 ? 1 : QuestionNumber), "Обновляем вопрос...");

    [RelayCommand]
    private void PreviousQuestion() =>
        _ = ExecuteAsync(MoveToPreviousAsync, "Возвращаемся к предыдущему вопросу...");

    [RelayCommand]
    private void NextQuestion() =>
        _ = TryRunMoveNextAsync();

    [RelayCommand]
    private void ChooseOption(object? parameter)
    {
        if (parameter is SessionOptionViewModel option)
            SelectedOption = option;
    }

    [RelayCommand]
    private async Task CancelSession()
    {
        var confirmed = await dialogService.ConfirmAsync(
            "Прервать тест",
            "Вы уверены, что хотите выйти? Текущая сессия будет отменена, а ответы не сохранятся.");

        if (!confirmed)
            return;

        await ExecuteAsync(async () =>
        {
            StopTimer();
            await studentSessionFlowService.CancelActiveSessionAsync();
            studentSessionFlowService.ShowCodeEntry();
        }, "Отменяем текущую сессию...");
    }

    private async Task LoadQuestionAsync(int number)
    {
        StopTimer();

        var question = await apiClient.GetAsync<SessionQuestionResponse>($"api/sessions/{_sessionId}/question/{number}")
            ?? throw new InvalidOperationException("Сервер не вернул вопрос теста.");

        TestName = question.TestName;
        QuestionNumber = question.QuestionNumber;
        QuestionCount = question.QuestionCount;
        QuestionText = question.Text;
        TimeLimitSec = question.TimeLimitSec;
        TimeRemainingSec = question.TimeLimitSec ?? 0;

        studentSessionFlowService.SetShellTitle(question.TestName);

        Options.Clear();

        foreach (var option in question.Options)
            Options.Add(new SessionOptionViewModel(option.Id, option.Text));

        SelectedOption = Options.FirstOrDefault(x => x.Id == question.SelectedAnswerOptionId);

        _questionShownAtUtc = DateTime.UtcNow;

        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(ProgressText));

        StartTimerIfNeeded();
    }

    private async Task MoveToPreviousAsync()
    {
        if (!CanGoBack)
            return;

        StopTimer();
        await SaveCurrentAnswerIfPossibleAsync();
        await LoadQuestionAsync(QuestionNumber - 1);
    }

    private async Task TryRunMoveNextAsync()
    {
        if (Interlocked.CompareExchange(ref _moveNextExclusive, 1, 0) != 0)
            return;

        try
        {
            await ExecuteAsync(
                MoveToNextCoreAsync,
                QuestionNumber == QuestionCount ? "Завершаем тест..." : "Сохраняем ответ...");
        }
        finally
        {
            Interlocked.Exchange(ref _moveNextExclusive, 0);
        }
    }

    private async Task MoveToNextCoreAsync()
    {
        if (SelectedOption is null)
            throw new InvalidOperationException("Сначала выберите вариант ответа.");

        StopTimer();
        await SaveCurrentAnswerAsync();

        if (QuestionNumber >= QuestionCount)
        {
            var finish = await apiClient.PostAsync<FinishSessionResponse>($"api/sessions/{_sessionId}/finish")
                ?? throw new InvalidOperationException("Не удалось завершить тестирование.");

            studentSessionFlowService.ShowFinished(new TestFinishedState(
                finish.SessionId,
                TestName,
                finish.FinishedAt,
                finish.ScaleScoreCount));
            return;
        }

        await LoadQuestionAsync(QuestionNumber + 1);
    }

    private async Task SaveCurrentAnswerIfPossibleAsync()
    {
        if (SelectedOption is null)
            return;

        await SaveCurrentAnswerAsync();
    }

    private async Task SaveCurrentAnswerAsync()
    {
        if (SelectedOption is null)
            throw new InvalidOperationException("Не выбран вариант ответа.");

        var elapsed = decimal.Round((decimal)(DateTime.UtcNow - _questionShownAtUtc).TotalSeconds, 2);

        if (TimeLimitSec is > 0)
            elapsed = Math.Min(elapsed, TimeLimitSec.Value);

        if (elapsed <= 0)
            elapsed = 0.1m;

        // Сервер: SubmitSessionAnswerValidator — не более 3600 сек.
        elapsed = Math.Min(elapsed, 3600m);

        await apiClient.PostAsync(
            $"api/sessions/{_sessionId}/answer",
            new SubmitSessionAnswerRequest(QuestionNumber, SelectedOption.Id, elapsed));
    }

    private void StartTimerIfNeeded()
    {
        if (TimeLimitSec is not > 0)
            return;

        _timer.Start();
    }

    private void StopTimer()
    {
        if (_timer.IsEnabled)
            _timer.Stop();
    }

    private void TimerOnTick(object? sender, EventArgs e)
    {
        if (TimeLimitSec is not > 0)
            return;

        if (TimeRemainingSec > 0)
            TimeRemainingSec--;

        if (TimeRemainingSec > 0)
            return;

        StopTimer();

        if (SelectedOption is not null)
        {
            _ = TryRunMoveNextAsync();
            return;
        }

        // Не упоминаем лимит времени — ученик не видит таймер, чтобы не влиять на ответы.
        ErrorMessage = "Выберите вариант ответа, чтобы продолжить.";
    }
}

public sealed record SessionOptionViewModel(int Id, string Text);
