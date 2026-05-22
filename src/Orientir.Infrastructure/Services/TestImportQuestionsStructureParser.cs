using ClosedXML.Excel;
using Orientir.Application.Common.Exceptions;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Проверяет и разбирает структуру листа «Вопросы» без полной сборки доменной модели.
/// </summary>
internal sealed class TestImportQuestionsStructureParser
{
    public ParsedQuestionSheetStructure Parse(IXLWorksheet worksheet)
    {
        var headerRow = worksheet.Row(1);

        EnsureHeader(headerRow, 1, "№вопроса");
        EnsureHeader(headerRow, 2, "Вопрос");
        EnsureHeader(headerRow, 3, "Шкала");
        EnsureHeader(headerRow, 4, "Направленность");

        var answerPairs = ParseAnswerPairs(headerRow);
        if (answerPairs.Count < 2)
            throw new AppException(
                "Лист «Вопросы»: требуется минимум две пары колонок «Ответ-N / Балл-N».");

        return new ParsedQuestionSheetStructure(answerPairs);
    }

    private static List<ParsedAnswerPairColumn> ParseAnswerPairs(IXLRow headerRow)
    {
        var pairs = new List<ParsedAnswerPairColumn>();
        var column = 5;
        var pairNumber = 1;

        while (true)
        {
            var answerHeader = headerRow.Cell(column).GetString().Trim();
            var scoreHeader = headerRow.Cell(column + 1).GetString().Trim();

            if (string.IsNullOrWhiteSpace(answerHeader) &&
                string.IsNullOrWhiteSpace(scoreHeader))
            {
                break;
            }

            if (!HeaderEquals(answerHeader, $"Ответ-{pairNumber}"))
                throw new AppException(
                    $"Лист «Вопросы»: ожидается колонка «Ответ-{pairNumber}» на позиции {column}.");

            if (!HeaderEquals(scoreHeader, $"Балл-{pairNumber}"))
                throw new AppException(
                    $"Лист «Вопросы»: ожидается колонка «Балл-{pairNumber}» на позиции {column + 1}.");

            pairs.Add(new ParsedAnswerPairColumn(pairNumber, column, column + 1));

            pairNumber++;
            column += 2;
        }

        return pairs;
    }

    private static void EnsureHeader(IXLRow row, int columnNumber, string expected)
    {
        var actual = row.Cell(columnNumber).GetString().Trim();
        if (!HeaderEquals(actual, expected))
            throw new AppException(
                $"Лист «Вопросы»: ожидается колонка «{expected}» на позиции {columnNumber}.");
    }

    private static bool HeaderEquals(string actual, string expected) =>
        string.Equals(NormalizeHeader(actual), NormalizeHeader(expected), StringComparison.OrdinalIgnoreCase);

    private static string NormalizeHeader(string header) =>
        new string(header
            .Trim()
            .ToLowerInvariant()
            .Where(ch => !char.IsWhiteSpace(ch) && ch != '-' && ch != '–' && ch != '—')
            .ToArray());
}

internal record ParsedQuestionSheetStructure(IReadOnlyList<ParsedAnswerPairColumn> AnswerPairs);

internal record ParsedAnswerPairColumn(int PairNumber, int AnswerColumn, int ScoreColumn);
