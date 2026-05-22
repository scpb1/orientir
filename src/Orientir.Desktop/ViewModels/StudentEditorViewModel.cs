using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Orientir.Desktop.Models.Students;
using Orientir.Desktop.Services;

namespace Orientir.Desktop.ViewModels;

public sealed partial class StudentEditorViewModel(
    IApiClient apiClient,
    INavigationService navigationService,
    IUserFeedbackService userFeedbackService) : ViewModelBase, INavigationAware
{
    public IReadOnlyList<GenderOption> GenderOptions { get; } = GenderOption.CreateDefault().Where(x => x.Value != Gender.Any).ToList();

    [ObservableProperty]
    private bool isCreateMode = true;

    [ObservableProperty]
    private int studentId;

    [ObservableProperty]
    private string pageTitle = "Добавление учащегося";

    [ObservableProperty]
    private string fullName = string.Empty;

    [ObservableProperty]
    private GenderOption? selectedGender;

    [ObservableProperty]
    private DateTime? birthDate = DateTime.Today.AddYears(-12);

    [ObservableProperty]
    private string enrollmentYearText = DateTime.Today.Year.ToString();

    [ObservableProperty]
    private string classLetter = string.Empty;

    public void OnNavigatedTo(object? parameter)
    {
        SelectedGender ??= GenderOptions.FirstOrDefault();

        if (parameter is StudentEditorNavigationState state)
        {
            IsCreateMode = state.IsCreateMode;
            StudentId = state.StudentId;
            PageTitle = state.IsCreateMode ? "Добавление учащегося" : "Редактирование учащегося";

            if (!state.IsCreateMode && state.StudentId > 0)
                _ = ExecuteAsync(LoadAsync, "Загружается карточка учащегося...");
        }
    }

    [RelayCommand]
    private void BackToStudents() => navigationService.NavigateTo<PsychologistShellViewModel>(new PsychologistShellNavigationState("students"));

    [RelayCommand]
    private void Save() => _ = ExecuteAsync(SaveAsync, IsCreateMode ? "Создаётся учащийся..." : "Сохраняются изменения...");

    private async Task LoadAsync()
    {
        var student = await apiClient.GetAsync<StudentDetailsResponse>($"api/students/{StudentId}");
        if (student is null)
            throw new InvalidOperationException("Карточка учащегося не была получена от backend.");

        FullName = student.FullName;
        SelectedGender = GenderOptions.FirstOrDefault(x => x.Value == student.Gender) ?? GenderOptions.First();
        BirthDate = student.BirthDate.ToDateTime(TimeOnly.MinValue);
        EnrollmentYearText = student.EnrollmentYear.ToString();
        ClassLetter = student.ClassLetter;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(FullName))
            throw new InvalidOperationException("Укажите ФИО учащегося.");

        if (BirthDate is null)
            throw new InvalidOperationException("Укажите дату рождения.");

        if (!int.TryParse(EnrollmentYearText, out var enrollmentYear))
            throw new InvalidOperationException("Год поступления должен быть числом.");

        if (string.IsNullOrWhiteSpace(ClassLetter))
            throw new InvalidOperationException("Укажите букву класса.");

        var normalizedLetter = char.ToUpperInvariant(ClassLetter.Trim()[0]);
        var birthDateOnly = DateOnly.FromDateTime(BirthDate.Value);
        var gender = SelectedGender?.Value ?? Gender.Male;

        if (IsCreateMode)
        {
            var response = await apiClient.PostAsync<CreateStudentRequest, CreateStudentResponse>(
                "api/students",
                new CreateStudentRequest(FullName.Trim(), gender, birthDateOnly, enrollmentYear, normalizedLetter));

            if (response is null)
                throw new InvalidOperationException("Backend не вернул результат создания учащегося.");

            userFeedbackService.ShowSuccess("Карточка учащегося создана.");
            navigationService.NavigateTo<StudentProfileViewModel>(response.Student.Id);
            return;
        }

        var updated = await apiClient.PutAsync<UpdateStudentRequest, StudentDetailsResponse>(
            $"api/students/{StudentId}",
            new UpdateStudentRequest(StudentId, FullName.Trim(), gender, birthDateOnly, enrollmentYear, normalizedLetter));

        if (updated is null)
            throw new InvalidOperationException("Backend не вернул результат сохранения учащегося.");

        userFeedbackService.ShowSuccess("Изменения учащегося сохранены.");
        navigationService.NavigateTo<StudentProfileViewModel>(updated.Id);
    }
    partial void OnFullNameChanged(string value) => ClearError();

    partial void OnSelectedGenderChanged(GenderOption? value) => ClearError();

    partial void OnBirthDateChanged(DateTime? value) => ClearError();

    partial void OnEnrollmentYearTextChanged(string value) => ClearError();

    partial void OnClassLetterChanged(string value) => ClearError();

    private void ClearError()
    {
        if (HasError)
            ErrorMessage = null;
    }
}

public sealed record StudentEditorNavigationState(int StudentId, bool IsCreateMode);
