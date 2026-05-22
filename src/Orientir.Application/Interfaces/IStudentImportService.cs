using Orientir.Domain.Enums;

namespace Orientir.Application.Interfaces;

/// <summary>
/// Сервис разбора Excel-файла с данными учащихся.
/// Реализация находится в Infrastructure (ClosedXML).
/// </summary>
public interface IStudentImportService
{
    /// <summary>
    /// Читает поток Excel и возвращает набор сырых строк.
    /// Каждая строка либо содержит данные, либо описание ошибки разбора.
    /// </summary>
    IEnumerable<StudentImportRow> ParseExcel(Stream stream);
}

/// <summary>
/// Одна строка из Excel-файла после разбора.
/// </summary>
/// <param name="RowNumber">Номер строки в файле (начиная с 2, т.к. 1-я — заголовок).</param>
/// <param name="FullName">ФИО учащегося (может быть null при ошибке чтения).</param>
/// <param name="Gender">Пол (null при ошибке разбора).</param>
/// <param name="BirthDate">Дата рождения (null при ошибке разбора).</param>
/// <param name="EnrollmentYear">Год поступления (null при ошибке разбора).</param>
/// <param name="ClassLetter">Буква класса (null при ошибке разбора).</param>
/// <param name="ParseError">Описание ошибки разбора; null если строка прочитана корректно.</param>
/// <param name="RequestedLogin">Логин из колонки H; null — сгенерировать автоматически.</param>
/// <param name="RequestedPassword">Пароль из колонки I; null — сгенерировать автоматически.</param>
public record StudentImportRow(
    int      RowNumber,
    string?  FullName,
    Gender?  Gender,
    DateOnly? BirthDate,
    int?     EnrollmentYear,
    char?    ClassLetter,
    string?  ParseError,
    string?  RequestedLogin = null,
    string?  RequestedPassword = null);
