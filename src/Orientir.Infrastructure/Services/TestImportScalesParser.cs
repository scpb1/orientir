using ClosedXML.Excel;
using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Entities;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Парсер листа «Шкалы» из Excel-шаблона теста.
/// </summary>
internal sealed class TestImportScalesParser
{
    public IReadOnlyList<ParsedScale> Parse(IXLWorksheet worksheet)
    {
        var rows = worksheet.RowsUsed().Skip(1).ToArray();
        var scales = new List<ParsedScale>();
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (row.IsEmpty())
                continue;

            var rawCode = row.Cell(1).GetString().Trim();
            var rawName = row.Cell(2).GetString().Trim();

            if (string.IsNullOrWhiteSpace(rawCode))
                throw new AppException($"Лист «Шкалы»: строка {row.RowNumber()} не содержит код шкалы.");

            if (string.IsNullOrWhiteSpace(rawName))
                throw new AppException($"Лист «Шкалы»: строка {row.RowNumber()} не содержит название шкалы.");

            var normalizedCode = rawCode.ToUpperInvariant();
            if (IsSystemCode(normalizedCode))
                continue;

            if (!seenCodes.Add(normalizedCode))
                throw new AppException(
                    $"Лист «Шкалы»: код шкалы «{normalizedCode}» дублируется (строка {row.RowNumber()}).");

            scales.Add(new ParsedScale(normalizedCode, rawName));
        }

        return scales;
    }

    private static bool IsSystemCode(string code) =>
        code is Scale.CodeOsn or Scale.CodeTimeB or Scale.CodeTimeD or Scale.CodeRisk;
}

internal record ParsedScale(string Code, string Name);
