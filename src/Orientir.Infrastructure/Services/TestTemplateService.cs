using ClosedXML.Excel;
using Orientir.Application.Interfaces;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Генератор минимального Excel-шаблона для импорта тестов.
/// </summary>
internal sealed class TestTemplateService : ITestTemplateService
{
    public byte[] GenerateTemplate()
    {
        using var workbook = new XLWorkbook();

        BuildSettingsSheet(workbook.AddWorksheet("Настройки"));
        BuildScalesSheet(workbook.AddWorksheet("Шкалы"));
        BuildQuestionsSheet(workbook.AddWorksheet("Вопросы"));
        BuildKeySheet(workbook.AddWorksheet("Ключ"));

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void BuildSettingsSheet(IXLWorksheet worksheet)
    {
        worksheet.Cell(1, 1).Value = "Поле";
        worksheet.Cell(1, 2).Value = "Значение";

        worksheet.Cell(2, 1).Value = "Название";
        worksheet.Cell(3, 1).Value = "Описание";
        worksheet.Cell(4, 1).Value = "Режим";
        worksheet.Cell(5, 1).Value = "Время на вопрос";
        worksheet.Cell(6, 1).Value = "Минимальный возраст";
        worksheet.Cell(7, 1).Value = "Максимальный возраст";
        worksheet.Cell(8, 1).Value = "Пол";

        worksheet.Cell(2, 2).Value = "Пример: Профориентация";
        worksheet.Cell(3, 2).Value = "Краткое описание теста";
        worksheet.Cell(4, 2).Value = "Шкалы";
        worksheet.Cell(5, 2).Value = "По умолчанию";
        worksheet.Cell(6, 2).Value = "0";
        worksheet.Cell(7, 2).Value = "99";
        worksheet.Cell(8, 2).Value = "Любой";

        FormatHeaderRow(worksheet, 1, 2);
        worksheet.Columns(1, 2).AdjustToContents();
    }

    private static void BuildScalesSheet(IXLWorksheet worksheet)
    {
        worksheet.Cell(1, 1).Value = "Код";
        worksheet.Cell(1, 2).Value = "Название";

        worksheet.Cell(2, 1).Value = "Т";
        worksheet.Cell(2, 2).Value = "Тревожность";

        FormatHeaderRow(worksheet, 1, 2);
        worksheet.Columns(1, 2).AdjustToContents();
    }

    private static void BuildQuestionsSheet(IXLWorksheet worksheet)
    {
        worksheet.Cell(1, 1).Value = "№вопроса";
        worksheet.Cell(1, 2).Value = "Вопрос";
        worksheet.Cell(1, 3).Value = "Шкала";
        worksheet.Cell(1, 4).Value = "Направленность";
        worksheet.Cell(1, 5).Value = "Ответ-1";
        worksheet.Cell(1, 6).Value = "Балл-1";
        worksheet.Cell(1, 7).Value = "Ответ-2";
        worksheet.Cell(1, 8).Value = "Балл-2";

        worksheet.Cell(2, 1).Value = 1;
        worksheet.Cell(2, 2).Value = "Мне нравится работать с людьми";
        worksheet.Cell(2, 3).Value = "Т";
        worksheet.Cell(2, 4).Value = "+";
        worksheet.Cell(2, 5).Value = "Да";
        worksheet.Cell(2, 6).Value = "1";
        worksheet.Cell(2, 7).Value = "Нет";
        worksheet.Cell(2, 8).Value = "0";

        FormatHeaderRow(worksheet, 1, 8);
        worksheet.Columns(1, 8).AdjustToContents();
    }

    private static void BuildKeySheet(IXLWorksheet worksheet)
    {
        worksheet.Cell(1, 1).Value = "№";
        worksheet.Cell(1, 2).Value = "Название проверки";
        worksheet.Cell(1, 3).Value = "Отображение";
        worksheet.Cell(1, 4).Value = "Тип параметра";
        worksheet.Cell(1, 5).Value = "Параметр";
        worksheet.Cell(1, 6).Value = "Нижняя граница";
        worksheet.Cell(1, 7).Value = "Верхняя граница";
        worksheet.Cell(1, 8).Value = "Пол";
        worksheet.Cell(1, 9).Value = "Мин.возраст";
        worksheet.Cell(1, 10).Value = "Макс.возраст";
        worksheet.Cell(1, 11).Value = "Интерпретация";
        worksheet.Cell(1, 12).Value = "Приоритет";
        worksheet.Cell(1, 13).Value = "Цвет";
        worksheet.Cell(1, 14).Value = "Риск";

        worksheet.Cell(2, 1).Value = 1;
        worksheet.Cell(2, 2).Value = "Норма";
        worksheet.Cell(2, 3).Value = "Да";
        worksheet.Cell(2, 4).Value = "Шкала";
        worksheet.Cell(2, 5).Value = "T";
        worksheet.Cell(2, 6).Value = "0";
        worksheet.Cell(2, 7).Value = "10";
        worksheet.Cell(2, 8).Value = "Любой";
        worksheet.Cell(2, 9).Value = "0";
        worksheet.Cell(2, 10).Value = "99";
        worksheet.Cell(2, 11).Value = "Базовая интерпретация";
        worksheet.Cell(2, 12).Value = "0";
        worksheet.Cell(2, 13).Value = "#808080";
        worksheet.Cell(2, 14).Value = "0";

        FormatHeaderRow(worksheet, 1, 14);
        worksheet.Columns(1, 14).AdjustToContents();
    }

    private static void FormatHeaderRow(IXLWorksheet worksheet, int rowNumber, int lastColumn)
    {
        var range = worksheet.Range(rowNumber, 1, rowNumber, lastColumn);
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.LightGray;
    }
}
