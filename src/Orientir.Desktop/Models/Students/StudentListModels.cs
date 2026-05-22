namespace Orientir.Desktop.Models.Students;

public sealed record StudentListItemResponse(
    int Id,
    string FullName,
    string Login,
    Gender Gender,
    int CurrentClass,
    string ClassLetter,
    int CurrentAge,
    string ClassDisplay,
    string? PsychologistVisiblePassword,
    bool IsFavorite,
    string? Note);

public enum Gender
{
    Any,
    Male,
    Female
}

public enum StudentSortBy
{
    ClassAsc,
    ClassDesc,
    AgeAsc,
    AgeDesc
}
