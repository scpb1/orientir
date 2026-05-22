using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Собирает доменную модель ключа теста из промежуточных строк Excel.
/// </summary>
internal sealed class TestImportKeyModelBuilder
{
    public IReadOnlyList<TestKey> Build(
        IReadOnlyCollection<ParsedKeyRow> rows,
        IReadOnlyCollection<Scale> scales)
    {
        EnsureCheckNumbersAreUnique(rows);

        var scalesByCode = scales.ToDictionary(scale => scale.Code, StringComparer.OrdinalIgnoreCase);
        var testKeys = new List<TestKey>(rows.Count);

        foreach (var row in rows.OrderBy(row => row.CheckNumber))
        {
            ValidateAgeRange(row);
            ValidateScoreBounds(row);

            var normalizedParameter = NormalizeParameter(row, scalesByCode);

            testKeys.Add(new TestKey
            {
                CheckNumber = row.CheckNumber,
                CheckName = row.CheckName,
                ShowInResult = row.ShowInResult,
                CheckType = row.CheckType,
                Parameter = normalizedParameter,
                ScoreLow = row.ScoreLow,
                ScoreHigh = row.ScoreHigh,
                Gender = row.Gender,
                MinAge = row.MinAge,
                MaxAge = row.MaxAge,
                Interpretation = row.Interpretation,
                Priority = row.Priority,
                Color = row.Color,
                Risk = row.Risk
            });
        }

        return testKeys;
    }

    private static void EnsureCheckNumbersAreUnique(IReadOnlyCollection<ParsedKeyRow> rows)
    {
        var duplicates = rows
            .GroupBy(row => row.CheckNumber)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .OrderBy(number => number)
            .ToArray();

        if (duplicates.Length > 0)
            throw new AppException($"Лист «Ключ»: дублируются номера проверок: {string.Join(", ", duplicates)}.");
    }

    private static void ValidateAgeRange(ParsedKeyRow row)
    {
        if (row.MinAge <= row.MaxAge)
            return;

        throw new AppException(
            $"Лист «Ключ»: строка {row.RowNumber} содержит некорректный диапазон возраста: {row.MinAge}-{row.MaxAge}.");
    }

    private static void ValidateScoreBounds(ParsedKeyRow row)
    {
        if (row.CheckType == CheckType.ComplexCondition)
        {
            if (row.ScoreLow is null && row.ScoreHigh is null)
                return;

            throw new AppException(
                $"Лист «Ключ»: строка {row.RowNumber} для типа ComplexCondition не должна содержать границы баллов.");
        }

        if (row.ScoreLow is null || row.ScoreHigh is null)
        {
            throw new AppException(
                $"Лист «Ключ»: строка {row.RowNumber} для типа {row.CheckType} должна содержать нижнюю и верхнюю границы.");
        }

        if (row.ScoreLow <= row.ScoreHigh)
            return;

        throw new AppException(
            $"Лист «Ключ»: строка {row.RowNumber} содержит некорректные границы: {row.ScoreLow} > {row.ScoreHigh}.");
    }

    private static string NormalizeParameter(
        ParsedKeyRow row,
        IReadOnlyDictionary<string, Scale> scalesByCode)
    {
        return row.CheckType switch
        {
            CheckType.Scale => NormalizeSingleScale(row, scalesByCode),
            CheckType.SumOfScales => NormalizeScaleList(row, scalesByCode),
            _ => row.Parameter.Trim()
        };
    }

    private static string NormalizeSingleScale(
        ParsedKeyRow row,
        IReadOnlyDictionary<string, Scale> scalesByCode)
    {
        var scaleCode = row.Parameter.Trim().ToUpperInvariant();
        if (scalesByCode.ContainsKey(scaleCode))
            return scaleCode;

        throw new AppException(
            $"Лист «Ключ»: строка {row.RowNumber} ссылается на неизвестную шкалу «{row.Parameter}».");
    }

    private static string NormalizeScaleList(
        ParsedKeyRow row,
        IReadOnlyDictionary<string, Scale> scalesByCode)
    {
        var scaleCodes = row.Parameter
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code => code.ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (scaleCodes.Length < 2)
        {
            throw new AppException(
                $"Лист «Ключ»: строка {row.RowNumber} для типа SumOfScales должна содержать минимум две шкалы.");
        }

        foreach (var scaleCode in scaleCodes)
        {
            if (!scalesByCode.ContainsKey(scaleCode))
            {
                throw new AppException(
                    $"Лист «Ключ»: строка {row.RowNumber} ссылается на неизвестную шкалу «{scaleCode}».");
            }
        }

        return string.Join(",", scaleCodes);
    }
}
