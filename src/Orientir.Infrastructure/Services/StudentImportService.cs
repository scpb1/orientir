using ClosedXML.Excel;
using Orientir.Application.Common;
using Orientir.Application.Interfaces;
using Orientir.Domain.Enums;
using System.Globalization;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Разбирает Excel-файл (.xlsx) с данными учащихся для пакетного импорта.
/// </summary>
/// <remarks>
/// Поддерживает два формата файла (строка 1 — заголовок, данные начинаются со строки 2):
/// <list type="table">
///   <item><term>Основной</term><description>A-G как ранее; при заголовках H=«Логин», I=«Пароль» можно оставить ячейки пустыми (тогда логин и пароль сгенерируются) или задать свои значения.</description></item>
///   <item><term>Совместимый</term><description>A=ФИО, B=Пол, C=Дата рождения, D=Год начала обучения, E=Буква класса</description></item>
/// </list>
/// </remarks>
internal sealed class StudentImportService : IStudentImportService
{
    /// <inheritdoc/>
    public IEnumerable<StudentImportRow> ParseExcel(Stream stream)
    {
        using var workbook  = new XLWorkbook(stream);
        var       worksheet = workbook.Worksheet(1);
        var       format    = DetectFormat(worksheet.Row(1));
        var       includeAuthColumns = format == StudentImportFormat.SplitName && HasCredentialColumns(worksheet.Row(1));

        // Строки с данными начинаются с 2-й (1-я — заголовок)
        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        for (var rowNum = 2; rowNum <= lastRow; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Пропускаем полностью пустые строки
            if (row.IsEmpty()) continue;

            var fullName = format switch
            {
                StudentImportFormat.SplitName => BuildFullName(
                    row.Cell(1).GetString(),
                    row.Cell(2).GetString(),
                    row.Cell(3).GetString()),
                _ => row.Cell(1).GetString().Trim(),
            };

            if (string.IsNullOrWhiteSpace(fullName))
            {
                yield return new StudentImportRow(rowNum, null, null, null, null, null,
                    format == StudentImportFormat.SplitName
                        ? "Колонки A-C (Фамилия, Имя, Отчество) не должны быть пустыми одновременно."
                        : "Колонка A (ФИО) не может быть пустой.");
                continue;
            }

            // Пол
            Gender? gender = null;
            var genderRaw = row.Cell(format == StudentImportFormat.SplitName ? 6 : 2).GetString().Trim();
            if (string.Equals(genderRaw, "Male",   StringComparison.OrdinalIgnoreCase) ||
                string.Equals(genderRaw, "М",      StringComparison.OrdinalIgnoreCase) ||
                string.Equals(genderRaw, "м",      StringComparison.OrdinalIgnoreCase))
                gender = Gender.Male;
            else if (string.Equals(genderRaw, "Female", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(genderRaw, "Ж",      StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(genderRaw, "ж",      StringComparison.OrdinalIgnoreCase))
                gender = Gender.Female;
            else
            {
                yield return new StudentImportRow(rowNum, fullName, null, null, null, null,
                    $"Колонка {(format == StudentImportFormat.SplitName ? "F" : "B")} (Пол): недопустимое значение «{genderRaw}». Ожидается Male/Female или М/Ж.");
                continue;
            }

            // Дата рождения
            DateOnly? birthDate = null;
            var birthCell = row.Cell(format == StudentImportFormat.SplitName ? 4 : 3);
            if (TryParseBirthDate(birthCell, out var parsedBirthDate))
            {
                birthDate = parsedBirthDate;
            }
            else
            {
                var birthRaw = birthCell.GetString().Trim();
                if (DateOnly.TryParseExact(birthRaw, "dd.MM.yyyy",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var parsed))
                {
                    birthDate = parsed;
                }
                else
                {
                    yield return new StudentImportRow(rowNum, fullName, gender, null, null, null,
                        $"Колонка {(format == StudentImportFormat.SplitName ? "D" : "C")} (Дата рождения): не удалось разобрать «{birthRaw}». Ожидается формат дд.мм.гггг.");
                    continue;
                }
            }

            // Год поступления
            int? enrollmentYear = null;
            var yearRaw = row.Cell(format == StudentImportFormat.SplitName ? 5 : 4).GetString().Trim();
            if (int.TryParse(yearRaw, out var year))
                enrollmentYear = year;
            else
            {
                yield return new StudentImportRow(rowNum, fullName, gender, birthDate, null, null,
                    $"Колонка {(format == StudentImportFormat.SplitName ? "E" : "D")} (Год поступления): ожидается целое число, получено «{yearRaw}».");
                continue;
            }

            // Буква класса
            char? classLetter = null;
            var letterRaw = row.Cell(format == StudentImportFormat.SplitName ? 7 : 5).GetString().Trim();
            if (letterRaw.Length == 1 && char.IsLetter(letterRaw[0]))
                classLetter = char.ToUpper(letterRaw[0]);
            else
            {
                yield return new StudentImportRow(rowNum, fullName, gender, birthDate, enrollmentYear, null,
                    $"Колонка {(format == StudentImportFormat.SplitName ? "G" : "E")} (Буква класса): ожидается одна буква, получено «{letterRaw}».");
                continue;
            }

            string? requestedLogin = null;
            string? requestedPassword = null;

            if (includeAuthColumns)
            {
                var loginRaw = row.Cell(8).GetString().Trim();
                var passwordRaw = row.Cell(9).GetString().Trim();
                requestedLogin = string.IsNullOrWhiteSpace(loginRaw) ? null : loginRaw;
                requestedPassword = string.IsNullOrWhiteSpace(passwordRaw) ? null : passwordRaw;

                if (requestedLogin is not null)
                {
                    var loginError = StudentImportCredentials.ValidateRequestedLogin(requestedLogin);
                    if (loginError is not null)
                    {
                        yield return new StudentImportRow(rowNum, fullName, gender, birthDate, enrollmentYear, classLetter, loginError);
                        continue;
                    }
                }

                if (requestedPassword is not null)
                {
                    var passwordError = StudentImportCredentials.ValidateRequestedPassword(requestedPassword);
                    if (passwordError is not null)
                    {
                        yield return new StudentImportRow(rowNum, fullName, gender, birthDate, enrollmentYear, classLetter, passwordError);
                        continue;
                    }
                }
            }

            yield return new StudentImportRow(rowNum, fullName, gender, birthDate, enrollmentYear, classLetter, null, requestedLogin, requestedPassword);
        }
    }

    private static bool HasCredentialColumns(IXLRow headerRow)
    {
        var headerLogin = headerRow.Cell(8).GetString().Trim().ToLowerInvariant();
        var headerPassword = headerRow.Cell(9).GetString().Trim().ToLowerInvariant();
        return headerLogin.Contains("логин", StringComparison.Ordinal) &&
               headerPassword.Contains("пароль", StringComparison.Ordinal);
    }

    private static StudentImportFormat DetectFormat(IXLRow headerRow)
    {
        var firstHeader  = headerRow.Cell(1).GetString().Trim().ToLowerInvariant();
        var secondHeader = headerRow.Cell(2).GetString().Trim().ToLowerInvariant();
        var thirdHeader  = headerRow.Cell(3).GetString().Trim().ToLowerInvariant();

        return firstHeader.Contains("фам")
               && secondHeader.Contains("им")
               && thirdHeader.Contains("отч")
            ? StudentImportFormat.SplitName
            : StudentImportFormat.FullName;
    }

    private static string BuildFullName(string surname, string firstName, string patronymic)
    {
        return string.Join(' ', new[]
        {
            surname.Trim(),
            firstName.Trim(),
            patronymic.Trim()
        }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private static bool TryParseBirthDate(IXLCell birthCell, out DateOnly birthDate)
    {
        if (birthCell.DataType == XLDataType.DateTime)
        {
            birthDate = DateOnly.FromDateTime(birthCell.GetDateTime());
            return true;
        }

        if (birthCell.TryGetValue<double>(out var oaValue))
        {
            birthDate = DateOnly.FromDateTime(DateTime.FromOADate(oaValue));
            return true;
        }

        birthDate = default;
        return false;
    }

    private enum StudentImportFormat
    {
        FullName,
        SplitName
    }
}
