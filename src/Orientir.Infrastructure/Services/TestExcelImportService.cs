using ClosedXML.Excel;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Domain.Entities;

namespace Orientir.Infrastructure.Services;

internal sealed class TestExcelImportService : ITestImportService
{
    private readonly TestImportSettingsParser _settingsParser = new();
    private readonly TestImportScalesParser _scalesParser = new();
    private readonly TestImportQuestionRowsParser _questionRowsParser = new();
    private readonly TestImportQuestionModelBuilder _questionModelBuilder = new();
    private readonly TestImportKeyRowsParser _keyRowsParser = new();
    private readonly TestImportKeyModelBuilder _keyModelBuilder = new();
    private readonly TestImportScaleCatalogBuilder _scaleCatalogBuilder = new();
    private readonly TestImportConsistencyValidator _consistencyValidator = new();

    public Test ParseExcel(Stream fileStream)
    {
        using var workbook = new XLWorkbook(fileStream);

        var settingsSheet = GetRequiredWorksheet(workbook, "Настройки");
        var scalesSheet = GetRequiredWorksheet(workbook, "Шкалы");
        var questionsSheet = GetRequiredWorksheet(workbook, "Вопросы");
        var keySheet = GetRequiredWorksheet(workbook, "Ключ");

        var settings = _settingsParser.Parse(settingsSheet);
        var parsedScales = _scalesParser.Parse(scalesSheet);
        var availableScales = _scaleCatalogBuilder.Build(parsedScales);
        var questionRows = _questionRowsParser.Parse(questionsSheet, settings.Mode);
        var keyRows = _keyRowsParser.Parse(keySheet, settings.Mode);

        _consistencyValidator.Validate(settings, questionRows, keyRows, availableScales);

        var builtQuestions = _questionModelBuilder.Build(questionRows, availableScales, settings.TimePerQuestion);
        var testKeys = _keyModelBuilder.Build(keyRows, availableScales);

        var test = new Test
        {
            Name = settings.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(settings.Description) ? null : settings.Description.Trim(),
            Mode = settings.Mode,
            TimePerQuestion = settings.TimePerQuestion,
            MinAge = settings.MinAge,
            MaxAge = settings.MaxAge,
            Gender = settings.Gender
        };

        foreach (var question in builtQuestions.Questions)
        {
            question.Test = test;
            test.Questions.Add(question);
        }

        foreach (var testKey in testKeys)
        {
            testKey.Test = test;
            test.TestKeys.Add(testKey);
        }

        return test;
    }

    private static IXLWorksheet GetRequiredWorksheet(XLWorkbook workbook, string worksheetName)
    {
        if (workbook.TryGetWorksheet(worksheetName, out var worksheet))
            return worksheet;

        throw new AppException($"Импорт теста: в Excel-файле отсутствует обязательный лист «{worksheetName}».");
    }
}
