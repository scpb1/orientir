using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;
using System.Text.RegularExpressions;

namespace Orientir.Infrastructure.Services;

internal sealed partial class TestImportConsistencyValidator
{
    public void Validate(
        ParsedTestSettings settings,
        IReadOnlyCollection<ParsedQuestionRow> questionRows,
        IReadOnlyCollection<ParsedKeyRow> keyRows,
        IReadOnlyCollection<Scale> availableScales)
    {
        if (questionRows.Count == 0)
            throw new AppException("Импорт теста: лист «Вопросы» не содержит ни одного вопроса.");

        if (keyRows.Count == 0)
            throw new AppException("Импорт теста: лист «Ключ» не содержит ни одной проверки.");

        var questionNumbers = questionRows
            .Select(row => row.Number)
            .ToHashSet();

        var usedQuestionScaleCodes = CollectUsedQuestionScaleCodes(settings, questionRows);
        var availableScaleCodes = availableScales
            .Select(scale => scale.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var keyRow in keyRows)
        {
            ValidateKeyRangeAgainstSettings(settings, keyRow);
            ValidateKeyGenderAgainstSettings(settings, keyRow);
            ValidateKeyParameter(settings, keyRow, usedQuestionScaleCodes, availableScaleCodes, questionNumbers);
        }
    }

    private static HashSet<string> CollectUsedQuestionScaleCodes(
        ParsedTestSettings settings,
        IReadOnlyCollection<ParsedQuestionRow> questionRows)
    {
        var usedScaleCodes = questionRows
            .SelectMany(row => row.ScaleCodes)
            .Select(code => code.ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (settings.Mode == TestMode.Simple)
            usedScaleCodes.Add(Scale.CodeOsn);

        usedScaleCodes.Add(Scale.CodeTimeB);

        if (settings.TimePerQuestion is not null)
            usedScaleCodes.Add(Scale.CodeTimeD);

        usedScaleCodes.Add(Scale.CodeRisk);

        return usedScaleCodes;
    }

    private static void ValidateKeyRangeAgainstSettings(ParsedTestSettings settings, ParsedKeyRow keyRow)
    {
        if (keyRow.MinAge < settings.MinAge || keyRow.MaxAge > settings.MaxAge)
        {
            throw new AppException(
                $"Лист «Ключ»: строка {keyRow.RowNumber} содержит возрастной диапазон {keyRow.MinAge}-{keyRow.MaxAge}, " +
                $"который выходит за рамки ограничений теста {settings.MinAge}-{settings.MaxAge} из листа «Настройки».");
        }
    }

    private static void ValidateKeyGenderAgainstSettings(ParsedTestSettings settings, ParsedKeyRow keyRow)
    {
        if (settings.Gender == Gender.Any || keyRow.Gender == Gender.Any || keyRow.Gender == settings.Gender)
            return;

        throw new AppException(
            $"Лист «Ключ»: строка {keyRow.RowNumber} содержит пол {keyRow.Gender}, который противоречит ограничению теста {settings.Gender} из листа «Настройки».");
    }

    private static void ValidateKeyParameter(
        ParsedTestSettings settings,
        ParsedKeyRow keyRow,
        IReadOnlySet<string> usedQuestionScaleCodes,
        IReadOnlySet<string> availableScaleCodes,
        IReadOnlySet<int> questionNumbers)
    {
        switch (keyRow.CheckType)
        {
            case CheckType.Scale:
                ValidateScaleReference(settings, keyRow, keyRow.Parameter, usedQuestionScaleCodes, availableScaleCodes);
                break;

            case CheckType.SumOfScales:
                foreach (var scaleCode in SplitScaleCodes(keyRow.Parameter))
                    ValidateScaleReference(settings, keyRow, scaleCode, usedQuestionScaleCodes, availableScaleCodes);
                break;

            case CheckType.Formula:
                ValidateFormula(settings, keyRow, usedQuestionScaleCodes, availableScaleCodes, questionNumbers);
                break;

            case CheckType.ComplexCondition:
                ValidateComplexCondition(settings, keyRow, usedQuestionScaleCodes, availableScaleCodes, questionNumbers);
                break;
        }
    }

    private static void ValidateFormula(
        ParsedTestSettings settings,
        ParsedKeyRow keyRow,
        IReadOnlySet<string> usedQuestionScaleCodes,
        IReadOnlySet<string> availableScaleCodes,
        IReadOnlySet<int> questionNumbers)
    {
        var formula = keyRow.Parameter.Trim();
        if (!FormulaAllowedCharsRegex().IsMatch(formula))
            throw new AppException($"Лист «Ключ»: строка {keyRow.RowNumber} содержит недопустимые символы в формуле.");

        ValidateQuestionReferences(keyRow, formula, questionNumbers);
        ValidateScaleTokens(settings, keyRow, formula, usedQuestionScaleCodes, availableScaleCodes);
    }

    private static void ValidateComplexCondition(
        ParsedTestSettings settings,
        ParsedKeyRow keyRow,
        IReadOnlySet<string> usedQuestionScaleCodes,
        IReadOnlySet<string> availableScaleCodes,
        IReadOnlySet<int> questionNumbers)
    {
        var expression = keyRow.Parameter.Trim();
        if (!ComplexConditionRegex().IsMatch(expression))
            throw new AppException($"Лист «Ключ»: строка {keyRow.RowNumber} содержит некорректное сложное условие.");

        ValidateQuestionReferences(keyRow, expression, questionNumbers);
        ValidateScaleTokens(settings, keyRow, expression, usedQuestionScaleCodes, availableScaleCodes);
    }

    private static void ValidateQuestionReferences(
        ParsedKeyRow keyRow,
        string expression,
        IReadOnlySet<int> questionNumbers)
    {
        foreach (Match match in QuestionReferenceRegex().Matches(expression))
        {
            var questionNumber = int.Parse(match.Groups[1].Value);
            if (!questionNumbers.Contains(questionNumber))
            {
                throw new AppException(
                    $"Лист «Ключ»: строка {keyRow.RowNumber} ссылается на вопрос [{questionNumber}], которого нет в листе «Вопросы».");
            }
        }
    }

    private static void ValidateScaleTokens(
        ParsedTestSettings settings,
        ParsedKeyRow keyRow,
        string expression,
        IReadOnlySet<string> usedQuestionScaleCodes,
        IReadOnlySet<string> availableScaleCodes)
    {
        var scaleCodes = ScaleTokenRegex().Matches(expression)
            .Select(match => match.Value.TrimEnd('*').ToUpperInvariant())
            .Where(token => token is not "И" and not "ИЛИ" and not "AND" and not "OR")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var scaleCode in scaleCodes)
            ValidateScaleReference(settings, keyRow, scaleCode, usedQuestionScaleCodes, availableScaleCodes);
    }

    private static void ValidateScaleReference(
        ParsedTestSettings settings,
        ParsedKeyRow keyRow,
        string rawScaleCode,
        IReadOnlySet<string> usedQuestionScaleCodes,
        IReadOnlySet<string> availableScaleCodes)
    {
        var scaleCode = rawScaleCode.Trim().ToUpperInvariant();

        if (!availableScaleCodes.Contains(scaleCode))
        {
            throw new AppException(
                $"Лист «Ключ»: строка {keyRow.RowNumber} ссылается на шкалу «{scaleCode}», которой нет в каталоге импорта.");
        }

        if (settings.Mode == TestMode.Simple &&
            scaleCode is not Scale.CodeOsn and not Scale.CodeTimeB and not Scale.CodeTimeD and not Scale.CodeRisk)
        {
            throw new AppException(
                $"Лист «Ключ»: строка {keyRow.RowNumber} использует шкалу «{scaleCode}», но тест работает в режиме Simple.");
        }

        if (scaleCode == Scale.CodeTimeD && settings.TimePerQuestion is null)
        {
            throw new AppException(
                $"Лист «Ключ»: строка {keyRow.RowNumber} использует шкалу «{Scale.CodeTimeD}», но в листе «Настройки» не задан лимит времени.");
        }

        if (!usedQuestionScaleCodes.Contains(scaleCode))
        {
            throw new AppException(
                $"Лист «Ключ»: строка {keyRow.RowNumber} ссылается на шкалу «{scaleCode}», которая не используется в вопросах теста.");
        }
    }

    private static IReadOnlyList<string> SplitScaleCodes(string parameter) =>
        parameter
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code => code.ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    [GeneratedRegex(@"^[\p{L}\d_\[\]\(\)\+\-\*/\.,<>=!%\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex FormulaAllowedCharsRegex();

    [GeneratedRegex(@"\[(\d+)\]", RegexOptions.CultureInvariant)]
    private static partial Regex QuestionReferenceRegex();

    [GeneratedRegex(@"\b[\p{L}_][\p{L}\d_]*\*?\b", RegexOptions.CultureInvariant)]
    private static partial Regex ScaleTokenRegex();

    [GeneratedRegex(@"(<=|>=|<>|!=|=|<|>)", RegexOptions.CultureInvariant)]
    private static partial Regex ComplexConditionRegex();
}
