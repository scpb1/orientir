using Orientir.Domain.Entities;

namespace Orientir.Application.Students.DTOs;

/// <summary>
/// Методы расширения для преобразования доменных сущностей в DTO учащихся.
/// User.Student обязательно должен быть загружен (Include) до вызова этих методов.
/// </summary>
public static class StudentMappings
{
    /// <summary>Преобразует связку User+Student в полный профиль.</summary>
    public static StudentDto ToDto(this User user, PsychologistBookmarkSnapshot? bookmark = null)
    {
        var s = user.Student
            ?? throw new InvalidOperationException(
                $"Навигационное свойство Student не загружено для User Id={user.Id}. " +
                "Убедитесь, что запрос использует .Include(u => u.Student).");

        return new StudentDto(
            user.Id,
            user.FullName,
            user.Login,
            s.Gender,
            s.BirthDate,
            s.EnrollmentYear,
            s.ClassLetter,
            s.CurrentClass,
            s.CurrentAge,
            user.PsychologistVisiblePassword,
            bookmark?.IsFavorite ?? false,
            bookmark?.Note);
    }

    /// <summary>Преобразует связку User+Student в краткую карточку для таблицы.</summary>
    public static StudentListItemDto ToListItemDto(this User user, PsychologistBookmarkSnapshot? bookmark = null)
    {
        var s = user.Student
            ?? throw new InvalidOperationException(
                $"Навигационное свойство Student не загружено для User Id={user.Id}.");

        var classDisplay = $"{s.CurrentClass}{s.ClassLetter}";

        return new StudentListItemDto(
            user.Id,
            user.FullName,
            user.Login,
            s.Gender,
            s.CurrentClass,
            s.ClassLetter,
            s.CurrentAge,
            classDisplay,
            user.PsychologistVisiblePassword,
            bookmark?.IsFavorite ?? false,
            bookmark?.Note);
    }
}
