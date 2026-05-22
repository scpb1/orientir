using ClosedXML.Excel;
using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Enums;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Парсер листа «Настройки» из Excel-шаблона теста.
/// </summary>
internal sealed class TestImportSettingsParser
{
    public ParsedTestSettings Parse(IXLWorksheet worksheet)
    {
        var rows = worksheet.RowsUsed()
            .ToDictionary(
                row => NormalizeKey(row.Cell(1).GetString()),
                row => row.Cell(2).GetString().Trim());

        var name = GetRequired(rows, "название");
        var description = GetRequired(rows, "описание");
        var mode = ParseMode(GetRequired(rows, "режим"));
        var timePerQuestion = ParseTimePerQuestion(GetRequired(rows, "времянавопрос"));
        var minAge = ParseAge(rows.GetValueOrDefault("минимальныйвозраст"), defaultValue: 0, "минимальный возраст");
        var maxAge = ParseAge(rows.GetValueOrDefault("максимальныйвозраст"), defaultValue: 99, "максимальный возраст");
        var gender = ParseGender(rows.GetValueOrDefault("пол"));

        return new ParsedTestSettings(
            name,
            description,
            mode,
            timePerQuestion,
            minAge,
            maxAge,
            gender);
    }

    private static string GetRequired(IReadOnlyDictionary<string, string> rows, string key)
    {
        if (rows.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
            return value.Trim();

        throw new AppException($"Лист «Настройки»: отсутствует обязательное поле «{key}».");
    }

    private static TestMode ParseMode(string rawMode) =>
        rawMode.Trim() switch
        {
            "Шкалы" => TestMode.Scales,
            "Простой" => TestMode.Simple,
            _ => throw new AppException(
                $"Лист «Настройки»: недопустимый режим «{rawMode}». Ожидается «Шкалы» или «Простой».")
        };

    private static int? ParseTimePerQuestion(string rawTime) =>
        rawTime.Trim() switch
        {
            "Нет" => null,
            "По умолчанию" => 0,
            var value when int.TryParse(value, out var parsed) && parsed > 0 => parsed,
            _ => throw new AppException(
                $"Лист «Настройки»: поле «Время на вопрос» должно содержать число, «По умолчанию» или «Нет», получено «{rawTime}».")
        };

    private static int ParseAge(string? rawValue, int defaultValue, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return defaultValue;

        if (int.TryParse(rawValue.Trim(), out var parsed) && parsed >= 0)
            return parsed;

        throw new AppException(
            $"Лист «Настройки»: поле «{fieldName}» должно содержать неотрицательное целое число.");
    }

    private static Gender ParseGender(string? rawGender)
    {
        if (string.IsNullOrWhiteSpace(rawGender) || rawGender.Trim().Equals("Любой", StringComparison.OrdinalIgnoreCase))
            return Gender.Any;

        return rawGender.Trim() switch
        {
            "М" => Gender.Male,
            "Ж" => Gender.Female,
            _ => throw new AppException(
                $"Лист «Настройки»: поле «Пол» должно содержать «М», «Ж» или «Любой».")
        };
    }

    private static string NormalizeKey(string key) =>
        new string(key
            .Trim()
            .ToLowerInvariant()
            .Where(ch => !char.IsWhiteSpace(ch) && ch != '.' && ch != ':' && ch != '-' && ch != '_')
            .ToArray());
}

internal record ParsedTestSettings(
    string Name,
    string Description,
    TestMode Mode,
    int? TimePerQuestion,
    int MinAge,
    int MaxAge,
    Gender Gender);
