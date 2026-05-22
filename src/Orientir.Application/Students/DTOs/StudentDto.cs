using Orientir.Domain.Enums;

namespace Orientir.Application.Students.DTOs;

/// <summary>
/// Полный профиль учащегося (для страницы ученика и ответа после создания/редактирования).
/// </summary>
/// <param name="Id">Идентификатор пользователя.</param>
/// <param name="FullName">ФИО.</param>
/// <param name="Login">Автогенерированный логин.</param>
/// <param name="Gender">Пол.</param>
/// <param name="BirthDate">Дата рождения.</param>
/// <param name="EnrollmentYear">Год поступления в 1-й класс.</param>
/// <param name="ClassLetter">Буква класса.</param>
/// <param name="CurrentClass">Текущий класс (вычисляется).</param>
/// <param name="CurrentAge">Текущий возраст в полных годах (вычисляется).</param>
/// <param name="PsychologistVisiblePassword">Пароль для передачи ученику (хранится для кабинета психолога).</param>
/// <param name="IsFavorite">Избранное в кабинете текущего психолога.</param>
/// <param name="Note">Личная заметка психолога об учащемся.</param>
public record StudentDto(
    int      Id,
    string   FullName,
    string   Login,
    Gender   Gender,
    DateOnly BirthDate,
    int      EnrollmentYear,
    char     ClassLetter,
    int      CurrentClass,
    int      CurrentAge,
    string?  PsychologistVisiblePassword,
    bool     IsFavorite,
    string?  Note);

/// <summary>
/// Краткая карточка учащегося для отображения в таблице.
/// </summary>
/// <param name="ClassDisplay">Класс в формате «5А», «10Б» и т.д.</param>
/// <param name="PsychologistVisiblePassword">Пароль для передачи ученику (кабинет психолога).</param>
/// <param name="IsFavorite">Избранное в кабинете текущего психолога.</param>
/// <param name="Note">Личная заметка психолога.</param>
public record StudentListItemDto(
    int    Id,
    string FullName,
    string Login,
    Gender Gender,
    int    CurrentClass,
    char   ClassLetter,
    int    CurrentAge,
    string ClassDisplay,
    string? PsychologistVisiblePassword,
    bool   IsFavorite,
    string? Note);

/// <summary>
/// Параметры фильтрации и сортировки для запроса списка учащихся.
/// </summary>
public record StudentListFilter
{
    /// <summary>Полнотекстовый поиск по ФИО.</summary>
    public string? Search { get; init; }

    /// <summary>Фильтр по классу в формате «5А», «10Б» и т.д.</summary>
    public string? ClassFilter { get; init; }

    /// <summary>Фильтр по полу.</summary>
    public Gender? Gender { get; init; }

    /// <summary>Минимальный возраст (включительно).</summary>
    public int? AgeFrom { get; init; }

    /// <summary>Максимальный возраст (включительно).</summary>
    public int? AgeTo { get; init; }

    /// <summary>Поле и направление сортировки.</summary>
    public StudentSortBy SortBy { get; init; } = StudentSortBy.ClassAsc;

    /// <summary>Показывать только учащихся из избранного текущего психолога.</summary>
    public bool OnlyFavorites { get; init; }

    /// <summary>Номер страницы (начиная с 1).</summary>
    public int Page { get; init; } = 1;

    /// <summary>Количество записей на странице.</summary>
    public int PageSize { get; init; } = 50;
}

/// <summary>
/// Частичное обновление заметки и избранного для пары психолог–учащийся.
/// </summary>
public sealed class UpsertPsychologistStudentBookmarkRequest
{
    public bool? IsFavorite { get; init; }
    public string? Note { get; init; }
}

/// <summary>
/// Варианты сортировки учащихся.
/// </summary>
public enum StudentSortBy
{
    /// <summary>По классу от младших к старшим (1 → 11).</summary>
    ClassAsc,
    /// <summary>По классу от старших к младшим (11 → 1).</summary>
    ClassDesc,
    /// <summary>По возрасту от младших к старшим.</summary>
    AgeAsc,
    /// <summary>По возрасту от старших к младшим.</summary>
    AgeDesc
}

/// <summary>
/// Результат импорта одного учащегося из Excel.
/// </summary>
/// <param name="RowNumber">Номер строки в файле (для локализации ошибок).</param>
/// <param name="FullName">ФИО учащегося.</param>
/// <param name="Login">Сгенерированный логин.</param>
/// <param name="Password">Сгенерированный пароль в открытом виде (для выдачи).</param>
/// <param name="Error">Описание ошибки строки, если импорт не удался.</param>
public record ImportStudentResultDto(
    int     RowNumber,
    string? FullName,
    string? Login,
    string? Password,
    string? Error)
{
    /// <summary>Импорт этой строки прошёл успешно.</summary>
    public bool IsSuccess => Error is null;
}
