namespace Orientir.Desktop.Models.Students;

public sealed record StudentDetailsResponse(
    int Id,
    string FullName,
    string Login,
    Gender Gender,
    DateOnly BirthDate,
    int EnrollmentYear,
    string ClassLetter,
    int CurrentClass,
    int CurrentAge,
    string? PsychologistVisiblePassword,
    bool IsFavorite,
    string? Note);

public sealed class UpsertPsychologistStudentBookmarkRequest
{
    public bool? IsFavorite { get; init; }
    public string? Note { get; init; }
}

public sealed record CreateStudentRequest(
    string FullName,
    Gender Gender,
    DateOnly BirthDate,
    int EnrollmentYear,
    char ClassLetter);

public sealed record UpdateStudentRequest(
    int Id,
    string FullName,
    Gender Gender,
    DateOnly BirthDate,
    int EnrollmentYear,
    char ClassLetter);

public sealed record CreateStudentResponse(
    StudentDetailsResponse Student,
    string PlainPassword);
