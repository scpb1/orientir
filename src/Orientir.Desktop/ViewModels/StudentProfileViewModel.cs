using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Students;
using Orientir.Desktop.Services;
using System.Windows;
using System.Windows.Media;

namespace Orientir.Desktop.ViewModels;

public sealed partial class StudentProfileViewModel(
    IApiClient apiClient,
    INavigationService navigationService,
    IUserFeedbackService userFeedbackService,
    IUiAssetService uiAssetService) : ViewModelBase, INavigationAware
{
    [ObservableProperty]
    private int studentId;

    [ObservableProperty]
    private string fullName = string.Empty;

    [ObservableProperty]
    private string login = string.Empty;

    [ObservableProperty]
    private string genderDisplay = string.Empty;

    [ObservableProperty]
    private string classDisplay = string.Empty;

    [ObservableProperty]
    private string birthDateDisplay = string.Empty;

    [ObservableProperty]
    private string ageDisplay = string.Empty;

    [ObservableProperty]
    private ImageSource? avatar;

    /// <summary>Пароль для входа ученика (хранится для кабинета психолога).</summary>
    [ObservableProperty]
    private string psychologistVisiblePassword = string.Empty;

    [ObservableProperty]
    private bool isFavorite;

    [ObservableProperty]
    private string noteDraft = string.Empty;

    private bool suppressFavoriteSync;

    public void OnNavigatedTo(object? parameter)
    {
        StudentId = parameter switch
        {
            int id => id,
            _ => 0
        };

        if (StudentId <= 0)
            return;

        _ = ExecuteAsync(LoadAsync, "Загружается профиль учащегося...");
    }

    [RelayCommand]
    private void BackToStudents() => navigationService.NavigateTo<PsychologistShellViewModel>(new PsychologistShellNavigationState("students"));

    [RelayCommand]
    private void EditStudent() =>
        navigationService.NavigateTo<StudentEditorViewModel>(new StudentEditorNavigationState(StudentId, false));

    [RelayCommand]
    private async Task SaveNoteAsync()
    {
        await ExecuteAsync(async () =>
        {
            await apiClient.PutNoContentAsync(
                $"api/students/{StudentId}/bookmark",
                new UpsertPsychologistStudentBookmarkRequest { IsFavorite = IsFavorite, Note = NoteDraft });

            await LoadAsync();
            userFeedbackService.ShowSuccess("Заметка сохранена.");
        }, "Сохраняем заметку...");
    }

    partial void OnIsFavoriteChanged(bool value)
    {
        if (suppressFavoriteSync)
            return;

        _ = ExecuteAsync(async () =>
        {
            await apiClient.PutNoContentAsync(
                $"api/students/{StudentId}/bookmark",
                new UpsertPsychologistStudentBookmarkRequest { IsFavorite = value, Note = null });

            userFeedbackService.ShowSuccess(value ? "Добавлено в избранное." : "Убрано из избранного.");
        }, "Обновляется избранное...");
    }

    [RelayCommand]
    private void CopyPassword()
    {
        if (string.IsNullOrWhiteSpace(PsychologistVisiblePassword))
            return;

        Clipboard.SetText(PsychologistVisiblePassword);
        userFeedbackService.ShowSuccess("Пароль скопирован.");
    }

    [RelayCommand]
    private void CopyLogin()
    {
        if (string.IsNullOrWhiteSpace(Login))
            return;

        Clipboard.SetText(Login);
        userFeedbackService.ShowSuccess("Логин скопирован.");
    }

    [RelayCommand]
    private async Task RegeneratePasswordAsync()
    {
        await ExecuteAsync(async () =>
        {
            var response = await apiClient.PostAsync<RegenerateStudentPasswordResponse>(
                $"api/students/{StudentId}/regenerate-password");

            if (response is null || string.IsNullOrWhiteSpace(response.PlainPassword))
                throw new InvalidOperationException("Не удалось получить новый пароль от сервера.");

            Login = response.Login;
            PsychologistVisiblePassword = response.PlainPassword;
            userFeedbackService.ShowSuccess("Новый пароль сохранён. Передайте его ученику — прежний пароль больше не подходит для входа.");
        }, "Генерируется новый пароль...");
    }

    private async Task LoadAsync()
    {
        var student = await apiClient.GetAsync<StudentDetailsResponse>($"api/students/{StudentId}");
        if (student is null)
            throw new InvalidOperationException("Профиль учащегося не был получен от backend.");

        FullName = student.FullName;
        Login = student.Login;
        Avatar = uiAssetService.GetStudentAvatar(student.Gender == Gender.Male);

        PsychologistVisiblePassword = student.PsychologistVisiblePassword ?? string.Empty;
        GenderDisplay = student.Gender switch
        {
            Gender.Male => "Мальчик",
            Gender.Female => "Девочка",
            _ => "Не указан"
        };
        ClassDisplay = $"{student.CurrentClass}{student.ClassLetter}";
        BirthDateDisplay = student.BirthDate.ToString("dd.MM.yyyy");
        AgeDisplay = $"{student.CurrentAge}";

        suppressFavoriteSync = true;
        IsFavorite = student.IsFavorite;
        suppressFavoriteSync = false;
        NoteDraft = student.Note ?? string.Empty;
    }
}
