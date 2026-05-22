using ClosedXML.Excel;
using Orientir.Application.Interfaces;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Генератор Excel-шаблона для пакетного импорта учащихся.
/// </summary>
internal sealed class StudentTemplateService : IStudentTemplateService
{
    public byte[] GenerateTemplate()
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.AddWorksheet("Учащиеся");

        worksheet.Cell(1, 1).Value = "Фамилия";
        worksheet.Cell(1, 2).Value = "Имя";
        worksheet.Cell(1, 3).Value = "Отчество";
        worksheet.Cell(1, 4).Value = "Дата рождения";
        worksheet.Cell(1, 5).Value = "Год начала обучения";
        worksheet.Cell(1, 6).Value = "Пол";
        worksheet.Cell(1, 7).Value = "Буква класса";
        worksheet.Cell(1, 8).Value = "Логин";
        worksheet.Cell(1, 9).Value = "Пароль";

        worksheet.Cell(2, 1).Value = "Иванов";
        worksheet.Cell(2, 2).Value = "Иван";
        worksheet.Cell(2, 3).Value = "Иванович";
        worksheet.Cell(2, 4).Value = "10.05.2012";
        worksheet.Cell(2, 5).Value = "2020";
        worksheet.Cell(2, 6).Value = "М";
        worksheet.Cell(2, 7).Value = "А";

        var headerRange = worksheet.Range(1, 1, 1, 9);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

        worksheet.Cell(1, 8).GetComment().AddText(
            "Необязательно: оставьте пустым — логин создастся автоматически. Или укажите свой (2–64 символа: буквы, цифры, . _ -), он будет приведён к нижнему регистру.");
        worksheet.Cell(1, 9).GetComment().AddText(
            "Необязательно: оставьте пустым — пароль сгенерируется (8 символов). Или задайте свой (8–72 символов).");

        worksheet.Columns(1, 9).AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
