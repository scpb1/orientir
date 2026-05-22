using ClosedXML.Excel;
using Orientir.Application.Common.Exceptions;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Проверяет структуру листа «Ключ» и фиксирует номера колонок.
/// </summary>
internal sealed class TestImportKeyStructureParser
{
    private static readonly string[] RequiredHeaders =
    [
        "№",
        "Название проверки",
        "Отображение",
        "Тип параметра",
        "Параметр",
        "Нижняя граница",
        "Верхняя граница",
        "Пол",
        "Мин.возраст",
        "Макс.возраст",
        "Интерпретация",
        "Приоритет",
        "Цвет",
        "Риск"
    ];

    public ParsedKeyStructure Parse(IXLWorksheet worksheet)
    {
        for (var index = 0; index < RequiredHeaders.Length; index++)
        {
            var columnNumber = index + 1;
            var expectedHeader = RequiredHeaders[index];
            var actualHeader = worksheet.Cell(1, columnNumber).GetString();

            if (!IsHeaderMatch(actualHeader, expectedHeader))
            {
                throw new AppException(
                    $"Лист «Ключ»: в колонке {columnNumber} ожидается заголовок «{expectedHeader}», получено «{actualHeader.Trim()}».");
            }
        }

        return new ParsedKeyStructure(RequiredHeaders.Length);
    }

    private static bool IsHeaderMatch(string actualHeader, string expectedHeader) =>
        NormalizeHeader(actualHeader) == NormalizeHeader(expectedHeader);

    private static string NormalizeHeader(string value) =>
        new string(value
            .Trim()
            .ToLowerInvariant()
            .Where(ch => !char.IsWhiteSpace(ch) && ch is not '.' and not ':' and not '-' and not '_')
            .ToArray());
}

internal readonly record struct ParsedKeyStructure(int LastColumn);
