using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Orientir.Desktop.Models.Common;
using Orientir.Desktop.Models.Students;
using Orientir.Desktop.Services;
using Orientir.Desktop.Views;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media;

namespace Orientir.Desktop.ViewModels;

public sealed partial class StudentsViewModel(
    IApiClient apiClient,
    INavigationService navigationService,
    IDialogService dialogService,
    IUserFeedbackService userFeedbackService,
    IUiAssetService uiAssetService) : ViewModelBase, INavigationAware
{
    private DispatcherTimer? _searchDebounceTimer;

    public ObservableCollection<StudentListItemViewModel> Students { get; } = [];
    public IReadOnlyList<GenderOption> GenderOptions { get; } = GenderOption.CreateDefault();
    public IReadOnlyList<SortOption> SortOptions { get; } = SortOption.CreateDefault();

    [ObservableProperty]
    private string pageTitle = "Учащиеся";

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private string classFilter = string.Empty;

    [ObservableProperty]
    private string ageFromText = string.Empty;

    [ObservableProperty]
    private string ageToText = string.Empty;

    [ObservableProperty]
    private GenderOption? selectedGender = GenderOption.CreateDefault().First();

    [ObservableProperty]
    private SortOption? selectedSort = SortOption.CreateDefault().First();

    [ObservableProperty]
    private bool onlyShowFavorites;

    [ObservableProperty]
    private int totalCount;


    [ObservableProperty]
    private int currentPage = 1;

    [ObservableProperty]
    private int pageSize = 200;

    public int TotalPages => TotalCount <= 0
        ? 1
        : (int)Math.Ceiling((double)TotalCount / PageSize);

    public bool CanGoPreviousPage => CurrentPage > 1;

    public bool CanGoNextPage => CurrentPage < TotalPages;

    public string PageInfo => TotalCount == 0
        ? "Нет учащихся"
        : $"Страница {CurrentPage} из {TotalPages}";

    public string ShowingInfo
    {
        get
        {
            if (TotalCount == 0 || Students.Count == 0)
                return "Показано: 0";

            var from = (CurrentPage - 1) * PageSize + 1;
            var to = from + Students.Count - 1;

            return $"Показано: {from}–{to} из {TotalCount}";
        }
    }

    partial void OnTotalCountChanged(int value)
    {
        NotifyPaginationChanged();
    }

    partial void OnCurrentPageChanged(int value)
    {
        NotifyPaginationChanged();
    }

    partial void OnPageSizeChanged(int value)
    {
        NotifyPaginationChanged();
    }

    private void NotifyPaginationChanged()
    {
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(CanGoPreviousPage));
        OnPropertyChanged(nameof(CanGoNextPage));
        OnPropertyChanged(nameof(PageInfo));
        OnPropertyChanged(nameof(ShowingInfo));
    }

    partial void OnSearchTextChanged(string value)
    {
        // Debounce: отложить поиск на 400ms после последнего нажатия клавиши
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };
        _searchDebounceTimer.Tick += (s, e) =>
        {
            _searchDebounceTimer.Stop();
            CurrentPage = 1;
            Refresh();
        };
        _searchDebounceTimer.Start();
    }

    public void OnNavigatedTo(object? parameter) => Refresh();

    [RelayCommand]
    private void ApplyFilters()
    {
        CurrentPage = 1;
        Refresh();
    }

    [RelayCommand]
    private void Refresh() =>
        _ = ExecuteAsync(LoadAsync, "Загружается список учащихся...");

    [RelayCommand]
    private void GoPreviousPage()
    {
        if (!CanGoPreviousPage)
            return;

        CurrentPage--;
        Refresh();
    }

    [RelayCommand]
    private void GoNextPage()
    {
        if (!CanGoNextPage)
            return;

        CurrentPage++;
        Refresh();
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        ClassFilter = string.Empty;
        AgeFromText = string.Empty;
        AgeToText = string.Empty;
        SelectedGender = GenderOptions.First();
        SelectedSort = SortOptions.First();
        OnlyShowFavorites = false;
        CurrentPage = 1;
        Refresh();
    }

    [RelayCommand]
    private void CreateStudent() =>
        navigationService.NavigateTo<StudentEditorViewModel>(new StudentEditorNavigationState(0, true));

    [RelayCommand]
    private async Task ImportStudents()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            Title = "Выберите Excel-файл со списком учащихся"
        };

        if (dialog.ShowDialog() != true)
            return;

        await ExecuteAsync(() => ImportStudentsAsync(dialog.FileName), "Импортируем учащихся из Excel...");
    }

    [RelayCommand]
    private async Task DeleteDisplayedStudents()
    {
        if (Students.Count == 0)
            return;

        var studentsToDelete = Students.ToList();

        var confirmed = await dialogService.ConfirmAsync(
            "Групповое удаление учащихся",
            $"Удалить всех найденных учащихся  в количестве {studentsToDelete.Count}? " +
            "Все связанные результаты этих учащихся тоже будут удалены.");

        if (!confirmed)
            return;

        await ExecuteAsync(async () =>
        {
            var deletedCount = 0;

            foreach (var student in studentsToDelete)
            {
                await apiClient.DeleteAsync($"api/students/{student.Id}");
                deletedCount++;
            }

            await LoadAsync();

            userFeedbackService.ShowSuccess($"Удалено учащихся: {deletedCount}.");
        }, "Удаляются отображённые учащиеся...");
    }

    [RelayCommand]
    private async Task DownloadTemplate()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = "orientir-students-template.xlsx",
            Title = "Сохранить шаблон импорта учащихся"
        };

        if (dialog.ShowDialog() != true)
            return;

        await ExecuteAsync(() => DownloadTemplateAsync(dialog.FileName), "Скачиваем шаблон импорта учащихся...");
    }

    [RelayCommand]
    private void OpenStudentProfile(object? parameter)
    {
        if (parameter is not StudentListItemViewModel student)
            return;

        navigationService.NavigateTo<StudentProfileViewModel>(student.Id);
    }

    [RelayCommand]
    private void EditStudent(object? parameter)
    {
        if (parameter is not StudentListItemViewModel student)
            return;

        navigationService.NavigateTo<StudentEditorViewModel>(new StudentEditorNavigationState(student.Id, false));
    }

    [RelayCommand]
    private async Task DeleteStudent(object? parameter)
    {
        if (parameter is not StudentListItemViewModel student)
            return;

        var confirmed = await dialogService.ConfirmAsync(
            "Удаление учащегося",
            $"Удалить учащегося «{student.FullName}»? Все связанные результаты тоже будут удалены.");

        if (!confirmed)
            return;

        await ExecuteAsync(async () =>
        {
            await apiClient.DeleteAsync($"api/students/{student.Id}");
            await LoadAsync();
            userFeedbackService.ShowSuccess($"Учащийся «{student.FullName}» удалён.");
        }, "Удаляется учащийся...");
    }

    internal async Task OnStudentFavoriteChangedAsync(StudentListItemViewModel item, bool newFavorite)
    {
        var revertTo = !newFavorite;
        await ExecuteAsync(async () =>
        {
            await apiClient.PutNoContentAsync(
                $"api/students/{item.Id}/bookmark",
                new UpsertPsychologistStudentBookmarkRequest { IsFavorite = newFavorite, Note = null });

            await LoadAsync();
            userFeedbackService.ShowSuccess(newFavorite ? "Добавлено в избранное." : "Убрано из избранного.");
        }, "Обновляется избранное...");

        if (HasError)
            item.SetFavoriteSilently(revertTo);
    }

    private async Task LoadAsync()
    {
        var path = BuildStudentsPath();
        var result = await apiClient.GetAsync<PagedResult<StudentListItemResponse>>(path);

        Students.Clear();

        foreach (var student in result?.Items ?? [])
        {
            Students.Add(new StudentListItemViewModel(
                this,
                student.Id,
                student.FullName,
                student.Login,
                student.ClassDisplay,
                student.CurrentAge,
                student.Gender,
                uiAssetService.GetStudentAvatar(student.Gender == Gender.Male),
                student.PsychologistVisiblePassword,
                student.IsFavorite,
                student.Note));
        }

        TotalCount = result?.TotalCount ?? 0;

        NotifyPaginationChanged();
    }

    private async Task ImportStudentsAsync(string filePath)
    {
        var result = await apiClient.PostFileAsync<IReadOnlyList<ImportStudentResultResponse>>("api/students/import", filePath)
            ?? [];

        var imported = result.Count(x => x.IsSuccess);
        var failed = result.Count - imported;
        var errorsFull = string.Join(Environment.NewLine, result.Where(x => !x.IsSuccess).Select(x => $"Строка {x.RowNumber}: {x.Error}"));
        var credentialRows = result
            .Where(x => x is { IsSuccess: true, Login: not null, Password: not null }
                        && !string.IsNullOrWhiteSpace(x.Login)
                        && !string.IsNullOrWhiteSpace(x.Password))
            .Select(x => new ImportCredentialRow(x.FullName ?? string.Empty, x.Login!, x.Password!))
            .ToList();
        var summary = $"Успешно импортировано: {imported}.{Environment.NewLine}С ошибками: {failed}.";

        await LoadAsync();

        var owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                    ?? System.Windows.Application.Current.MainWindow;
        var dialog = new ImportStudentsResultWindow(summary, credentialRows.Count > 0 ? credentialRows : null, string.IsNullOrWhiteSpace(errorsFull) ? null : errorsFull)
        {
            Owner = owner
        };
        dialog.ShowDialog();

        userFeedbackService.ShowSuccess($"Импорт учащихся завершён: обработано {result.Count} строк.");
    }

    private async Task DownloadTemplateAsync(string filePath)
    {
        var content = await apiClient.DownloadBytesAsync("api/students/template");
        await File.WriteAllBytesAsync(filePath, content);

        userFeedbackService.ShowSuccess("Шаблон импорта учащихся сохранён.");
    }

    private string BuildStudentsPath()
    {
        var query = new List<string>();

        if (!string.IsNullOrWhiteSpace(SearchText))
            query.Add($"search={Uri.EscapeDataString(SearchText.Trim())}");

        if (!string.IsNullOrWhiteSpace(ClassFilter))
            query.Add($"classFilter={Uri.EscapeDataString(ClassFilter.Trim())}");

        if (SelectedGender is { Value: not Gender.Any })
            query.Add($"gender={SelectedGender.Value}");

        if (int.TryParse(AgeFromText, out var ageFrom))
            query.Add($"ageFrom={ageFrom}");

        if (int.TryParse(AgeToText, out var ageTo))
            query.Add($"ageTo={ageTo}");

        if (OnlyShowFavorites)
            query.Add("onlyFavorites=true");

        query.Add($"page={CurrentPage}");
        query.Add($"pageSize={PageSize}");

        query.Add($"sortBy={SelectedSort?.Value ?? StudentSortBy.ClassAsc}");

        var builder = new StringBuilder("api/students");

        if (query.Count > 0)
            builder.Append('?').Append(string.Join('&', query));

        return builder.ToString();
    }
}

/// <summary>Строка списка учащихся; избранное синхронизируется с API при переключении чекбокса.</summary>
public sealed partial class StudentListItemViewModel : ObservableObject
{
    private readonly StudentsViewModel parent;
    private bool suppressFavorite;

    public int Id { get; }

    public string FullName { get; }

    public string Login { get; }

    public string ClassDisplay { get; }

    public int CurrentAge { get; }

    public Gender Gender { get; }

    public ImageSource Avatar { get; }

    public string? PsychologistVisiblePassword { get; }

    public string? Note { get; }

    [ObservableProperty]
    private bool isFavorite;

    public StudentListItemViewModel(
        StudentsViewModel parent,
        int id,
        string fullName,
        string login,
        string classDisplay,
        int currentAge,
        Gender gender,
        ImageSource avatar,
        string? psychologistVisiblePassword,
        bool isFavorite,
        string? note)
    {
        this.parent = parent;
        Id = id;
        FullName = fullName;
        Login = login;
        ClassDisplay = classDisplay;
        CurrentAge = currentAge;
        Gender = gender;
        Avatar = avatar;
        PsychologistVisiblePassword = psychologistVisiblePassword;
        Note = note;

        suppressFavorite = true;
        IsFavorite = isFavorite;
        suppressFavorite = false;
    }

    partial void OnIsFavoriteChanged(bool value)
    {
        if (suppressFavorite)
            return;

        _ = parent.OnStudentFavoriteChangedAsync(this, value);
    }

    internal void SetFavoriteSilently(bool value)
    {
        suppressFavorite = true;
        IsFavorite = value;
        suppressFavorite = false;
    }

    public string GenderDisplay => Gender switch
    {
        Gender.Male => "М",
        Gender.Female => "Ж",
        _ => "—"
    };

    public string PasswordForListDisplay =>
        string.IsNullOrWhiteSpace(PsychologistVisiblePassword) ? "—" : PsychologistVisiblePassword!;

    /// <summary>Показ строки заметки в списке.</summary>
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
}

public sealed record GenderOption(string Title, Gender Value)
{
    public static IReadOnlyList<GenderOption> CreateDefault() =>
    [
        new("Все", Gender.Any),
        new("Мальчики", Gender.Male),
        new("Девочки", Gender.Female)
    ];
}

public sealed record SortOption(string Title, StudentSortBy Value)
{
    public static IReadOnlyList<SortOption> CreateDefault() =>
    [
        new("Сначала младшие классы", StudentSortBy.ClassAsc),
        new("Сначала старшие классы", StudentSortBy.ClassDesc),
        new("Сначала младший возраст", StudentSortBy.AgeAsc),
        new("Сначала старший возраст", StudentSortBy.AgeDesc)
    ];
}
