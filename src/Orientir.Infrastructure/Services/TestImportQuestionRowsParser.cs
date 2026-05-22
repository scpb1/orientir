using ClosedXML.Excel;
using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;
using System.Globalization;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Читает строки листа «Вопросы» как промежуточную модель импорта.
/// </summary>
internal sealed class TestImportQuestionRowsParser
{
    private readonly TestImportQuestionsStructureParser _structureParser = new();

    public IReadOnlyList<ParsedQuestionRow> Parse(
        IXLWorksheet worksheet,
        TestMode mode = TestMode.Scales)
    {
        var structure = _structureParser.Parse(worksheet);
        var rows = new List<ParsedQuestionRow>();
        List<ParsedQuestionAnswer>? answerTemplate = null;

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            var row = worksheet.Row(rowNumber);
            if (row.IsEmpty())
                continue;

            var questionNumber = ParseQuestionNumber(row, rowNumber);
            var questionText = ParseRequiredCell(row, 2, rowNumber, "Вопрос");
            var scaleCodes = ParseScaleCodes(row.Cell(3).GetString().Trim(), mode, rowNumber);
            var direction = ParseDirection(row.Cell(4).GetString().Trim(), rowNumber);
            var answers = ParseAnswers(row, structure.AnswerPairs, rowNumber, answerTemplate, scaleCodes.Count);
            answers = ApplyDirection(answers, direction, scaleCodes.Count);

            if (HasExplicitAnswers(row, structure.AnswerPairs))
                answerTemplate = answers.Select(answer => answer with { }).ToList();

            rows.Add(new ParsedQuestionRow(
                rowNumber,
                questionNumber,
                questionText,
                scaleCodes,
                direction,
                answers));
        }

        return rows;
    }

    private static int ParseQuestionNumber(IXLRow row, int rowNumber)
    {
        var rawValue = row.Cell(1).GetString().Trim();
        if (int.TryParse(rawValue, out var number) && number > 0)
            return number;

        throw new AppException(
            $"Лист «Вопросы»: строка {rowNumber} содержит некорректный номер вопроса «{rawValue}».");
    }

    private static string ParseRequiredCell(IXLRow row, int columnNumber, int rowNumber, string caption)
    {
        var value = row.Cell(columnNumber).GetString().Trim();
        if (!string.IsNullOrWhiteSpace(value))
            return value;

        throw new AppException(
            $"Лист «Вопросы»: строка {rowNumber} не содержит обязательное поле «{caption}».");
    }

    private static QuestionDirection ParseDirection(string rawValue, int rowNumber)
    {
        if (string.IsNullOrWhiteSpace(rawValue) || rawValue == "+")
            return QuestionDirection.Positive;

        if (rawValue is "-" or "−")
            return QuestionDirection.Negative;

        throw new AppException(
            $"Лист «Вопросы»: строка {rowNumber} содержит недопустимую направленность «{rawValue}». Ожидается +, -, − или пустое значение.");
    }

    private static List<ParsedQuestionAnswer> ParseAnswers(
        IXLRow row,
        IReadOnlyList<ParsedAnswerPairColumn> answerPairs,
        int rowNumber,
        List<ParsedQuestionAnswer>? answerTemplate,
        int scaleCount)
    {
        if (HasExplicitAnswers(row, answerPairs))
            return ParseExplicitAnswers(row, answerPairs, rowNumber, scaleCount);

        if (answerTemplate is not null)
            return answerTemplate.Select(answer => answer with { }).ToList();

        throw new AppException(
            $"Лист «Вопросы»: строка {rowNumber} не содержит вариантов ответов и не может использовать шаблон, потому что он ещё не задан.");
    }

    private static List<ParsedQuestionAnswer> ParseExplicitAnswers(
        IXLRow row,
        IReadOnlyList<ParsedAnswerPairColumn> answerPairs,
        int rowNumber,
        int scaleCount)
    {
        var answers = new List<ParsedQuestionAnswer>();

        foreach (var pair in answerPairs)
        {
            var answerText = row.Cell(pair.AnswerColumn).GetString().Trim();
            var scoreRaw = row.Cell(pair.ScoreColumn).GetString().Trim();

            if (string.IsNullOrWhiteSpace(answerText) && string.IsNullOrWhiteSpace(scoreRaw))
                throw new AppException(
                    $"Лист «Вопросы»: строка {rowNumber} содержит неполный набор ответов. Если используются свои ответы, должны быть заполнены все пары «Ответ-N / Балл-N».");

            if (string.IsNullOrWhiteSpace(answerText) || string.IsNullOrWhiteSpace(scoreRaw))
                throw new AppException(
                    $"Лист «Вопросы»: строка {rowNumber} содержит неполную пару «Ответ-{pair.PairNumber} / Балл-{pair.PairNumber}».");

            answers.Add(new ParsedQuestionAnswer(answerText, ParseScores(scoreRaw, scaleCount, rowNumber, pair.PairNumber)));
        }

        return answers;
    }

    private static IReadOnlyList<string> ParseScaleCodes(string rawValue, TestMode mode, int rowNumber)
    {
        if (mode == TestMode.Simple)
            return [Scale.CodeOsn];

        if (string.IsNullOrWhiteSpace(rawValue))
            throw new AppException($"Лист «Вопросы»: строка {rowNumber} не содержит код шкалы.");

        var scaleCodes = rawValue
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code => code.ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (scaleCodes.Length == 0)
            throw new AppException($"Лист «Вопросы»: строка {rowNumber} не содержит корректных кодов шкал.");

        return scaleCodes;
    }

    private static IReadOnlyList<decimal> ParseScores(
        string rawValue,
        int scaleCount,
        int rowNumber,
        int pairNumber)
    {
        var rawScores = rawValue
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (rawScores.Length != scaleCount)
        {
            throw new AppException(
                $"Лист «Вопросы»: строка {rowNumber}, пара Ответ-{pairNumber} содержит {rawScores.Length} значений балла, а шкал у вопроса {scaleCount}.");
        }

        var parsedScores = new List<decimal>(rawScores.Length);
        foreach (var rawScore in rawScores)
        {
            if (!decimal.TryParse(rawScore, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedScore) &&
                !decimal.TryParse(rawScore, NumberStyles.Number, CultureInfo.GetCultureInfo("ru-RU"), out parsedScore))
            {
                throw new AppException(
                    $"Лист «Вопросы»: строка {rowNumber}, пара Ответ-{pairNumber} содержит некорректный балл «{rawScore}».");
            }

            parsedScores.Add(parsedScore);
        }

        return parsedScores;
    }

    private static bool HasExplicitAnswers(IXLRow row, IReadOnlyList<ParsedAnswerPairColumn> answerPairs) =>
        answerPairs.Any(pair =>
            !string.IsNullOrWhiteSpace(row.Cell(pair.AnswerColumn).GetString()) ||
            !string.IsNullOrWhiteSpace(row.Cell(pair.ScoreColumn).GetString()));

    private static List<ParsedQuestionAnswer> ApplyDirection(
        List<ParsedQuestionAnswer> answers,
        QuestionDirection direction,
        int scaleCount)
    {
        if (direction != QuestionDirection.Negative || scaleCount != 1)
            return answers;

        var maxScore = answers.Max(answer => answer.Scores[0]);

        return answers
            .Select(answer => new ParsedQuestionAnswer(
                answer.Text,
                [maxScore - answer.Scores[0]]))
            .ToList();
    }
}

internal record ParsedQuestionRow(
    int RowNumber,
    int Number,
    string Text,
    IReadOnlyList<string> ScaleCodes,
    QuestionDirection Direction,
    IReadOnlyList<ParsedQuestionAnswer> Answers);

internal record ParsedQuestionAnswer(string Text, IReadOnlyList<decimal> Scores);
