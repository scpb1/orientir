using ClosedXML.Excel;
using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Enums;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Orientir.Infrastructure.Services;

internal sealed partial class TestImportKeyRowsParser
{
    private readonly TestImportKeyStructureParser _structureParser = new();

    public IReadOnlyList<ParsedKeyRow> Parse(
        IXLWorksheet worksheet,
        TestMode mode = TestMode.Scales)
    {
        var structure = _structureParser.Parse(worksheet);
        var rows = new List<ParsedKeyRow>();
        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            var row = worksheet.Row(rowNumber);
            if (IsRowEmpty(row, structure.LastColumn))
                continue;

            var checkType = ParseCheckType(row.Cell(4).GetString().Trim(), rowNumber, mode);

            rows.Add(new ParsedKeyRow(
                rowNumber,
                ParseRequiredInt(row, 1, rowNumber, "№"),
                ParseRequiredText(row, 2, rowNumber, "Название проверки"),
                ParseShowInResult(row.Cell(3).GetString().Trim(), rowNumber),
                checkType,
                ParseParameter(row.Cell(5).GetString().Trim(), rowNumber, checkType, mode),
                ParseOptionalDecimal(row.Cell(6).GetString().Trim(), rowNumber, "Нижняя граница"),
                ParseOptionalDecimal(row.Cell(7).GetString().Trim(), rowNumber, "Верхняя граница"),
                ParseGender(row.Cell(8).GetString().Trim(), rowNumber),
                ParseOptionalInt(row.Cell(9).GetString().Trim(), rowNumber, "Мин.возраст", 0),
                ParseOptionalInt(row.Cell(10).GetString().Trim(), rowNumber, "Макс.возраст", 99),
                ParseRequiredText(row, 11, rowNumber, "Интерпретация"),
                ParsePriority(row.Cell(12).GetString().Trim(), rowNumber),
                ParseColor(row.Cell(13), rowNumber),
                ParseRisk(row.Cell(14).GetString().Trim(), rowNumber)));
        }

        return rows;
    }

    private static bool IsRowEmpty(IXLRow row, int lastColumn) =>
        Enumerable.Range(1, lastColumn)
            .All(columnNumber => string.IsNullOrWhiteSpace(row.Cell(columnNumber).GetString()));

    private static string ParseRequiredText(IXLRow row, int columnNumber, int rowNumber, string fieldName)
    {
        var value = row.Cell(columnNumber).GetString().Trim();
        if (!string.IsNullOrWhiteSpace(value))
            return value;

        throw new AppException($"Лист «Ключ»: строка {rowNumber} не содержит обязательное поле «{fieldName}».");
    }

    private static int ParseRequiredInt(IXLRow row, int columnNumber, int rowNumber, string fieldName)
    {
        var rawValue = row.Cell(columnNumber).GetString().Trim();
        if (int.TryParse(rawValue, out var value) && value > 0)
            return value;

        throw new AppException($"Лист «Ключ»: строка {rowNumber} содержит некорректное значение поля «{fieldName}»: «{rawValue}».");
    }

    private static bool ParseShowInResult(string rawValue, int rowNumber)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return true;

        return rawValue.ToLowerInvariant() switch
        {
            "да" => true,
            "нет" => false,
            _ => throw new AppException(
                $"Лист «Ключ»: строка {rowNumber} содержит недопустимое значение поля «Отображение»: «{rawValue}». Ожидается «Да» или «Нет».")
        };
    }

    private static CheckType ParseCheckType(string rawValue, int rowNumber, TestMode mode)
    {
        if (string.IsNullOrWhiteSpace(rawValue) && mode == TestMode.Simple)
            return CheckType.Scale;

        if (string.IsNullOrWhiteSpace(rawValue))
            throw new AppException($"Лист «Ключ»: строка {rowNumber} не содержит обязательное поле «Тип параметра».");

        return NormalizeToken(rawValue) switch
        {
            "шкала" or "scale" => CheckType.Scale,
            "формула" or "formula" => CheckType.Formula,
            "суммашкал" or "sumofscales" => CheckType.SumOfScales,
            "сложноеусловие" or "complexcondition" => CheckType.ComplexCondition,
            _ => throw new AppException(
                $"Лист «Ключ»: строка {rowNumber} содержит недопустимый тип параметра «{rawValue}».")
        };
    }

    private static string ParseParameter(string rawValue, int rowNumber, CheckType checkType, TestMode mode)
    {
        if (mode == TestMode.Simple && checkType == CheckType.Scale && string.IsNullOrWhiteSpace(rawValue))
            return "ОСН";

        if (!string.IsNullOrWhiteSpace(rawValue))
            return rawValue.Trim();

        throw new AppException($"Лист «Ключ»: строка {rowNumber} не содержит обязательное поле «Параметр».");
    }

    private static decimal? ParseOptionalDecimal(string rawValue, int rowNumber, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return null;

        var culture = rawValue.Contains(',') && !rawValue.Contains('.')
            ? CultureInfo.GetCultureInfo("ru-RU")
            : CultureInfo.InvariantCulture;

        if (decimal.TryParse(rawValue, NumberStyles.Number, culture, out var parsedValue) ||
            decimal.TryParse(rawValue, NumberStyles.Number, CultureInfo.GetCultureInfo("ru-RU"), out parsedValue) ||
            decimal.TryParse(rawValue, NumberStyles.Number, CultureInfo.InvariantCulture, out parsedValue))
            return parsedValue;

        throw new AppException(
            $"Лист «Ключ»: строка {rowNumber} содержит некорректное значение поля «{fieldName}»: «{rawValue}».");
    }

    private static Gender ParseGender(string rawValue, int rowNumber)
    {
        if (string.IsNullOrWhiteSpace(rawValue) || rawValue.Equals("Любой", StringComparison.OrdinalIgnoreCase))
            return Gender.Any;

        return rawValue.ToUpperInvariant() switch
        {
            "М" => Gender.Male,
            "Ж" => Gender.Female,
            _ => throw new AppException(
                $"Лист «Ключ»: строка {rowNumber} содержит недопустимое значение поля «Пол»: «{rawValue}».")
        };
    }

    private static int ParseOptionalInt(string rawValue, int rowNumber, string fieldName, int defaultValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return defaultValue;

        if (int.TryParse(rawValue, out var parsedValue) && parsedValue >= 0)
            return parsedValue;

        throw new AppException(
            $"Лист «Ключ»: строка {rowNumber} содержит некорректное значение поля «{fieldName}»: «{rawValue}».");
    }

    private static int ParsePriority(string rawValue, int rowNumber)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return 0;

        if (int.TryParse(rawValue, out var priority) && priority is >= 0 and <= 3)
            return priority;

        throw new AppException(
            $"Лист «Ключ»: строка {rowNumber} содержит недопустимый приоритет «{rawValue}». Ожидается число от 0 до 3.");
    }

    private static string? ParseColor(IXLCell cell, int rowNumber)
    {
        var rawValue = cell.GetString().Trim();
        if (!string.IsNullOrWhiteSpace(rawValue))
        {
            var normalizedColor = rawValue.ToUpperInvariant();
            if (HexColorRegex().IsMatch(normalizedColor))
                return normalizedColor;

            throw new AppException(
                $"Лист «Ключ»: строка {rowNumber} содержит некорректный цвет «{rawValue}». Ожидается формат #RRGGBB.");
        }

        var color = cell.Style.Fill.BackgroundColor.Color;
        if (color.A == 0)
            return null;

        if (color.R == 255 && color.G == 255 && color.B == 255)
            return null;

        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    private static decimal ParseRisk(string rawValue, int rowNumber)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return 0m;

        var risk = ParseOptionalDecimal(rawValue, rowNumber, "Риск");
        if (risk >= 0)
            return risk.Value;

        throw new AppException($"Лист «Ключ»: строка {rowNumber} содержит отрицательное значение поля «Риск».");
    }

    private static string NormalizeToken(string value) =>
        new string(value
            .Trim()
            .ToLowerInvariant()
            .Where(ch => !char.IsWhiteSpace(ch) && ch is not '.' and not ':' and not '-' and not '_')
            .ToArray());

    [GeneratedRegex("^#[0-9A-F]{6}$", RegexOptions.CultureInvariant)]
    private static partial Regex HexColorRegex();
}

internal record ParsedKeyRow(
    int RowNumber,
    int CheckNumber,
    string CheckName,
    bool ShowInResult,
    CheckType CheckType,
    string Parameter,
    decimal? ScoreLow,
    decimal? ScoreHigh,
    Gender Gender,
    int MinAge,
    int MaxAge,
    string Interpretation,
    int Priority,
    string? Color,
    decimal Risk);
