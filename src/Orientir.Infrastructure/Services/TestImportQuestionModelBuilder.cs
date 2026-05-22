using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Entities;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Собирает доменную модель вопросов теста из промежуточной модели импорта.
/// </summary>
internal sealed class TestImportQuestionModelBuilder
{
    public BuiltQuestionModel Build(
        IReadOnlyList<ParsedQuestionRow> rows,
        IReadOnlyList<Scale> availableScales,
        int? timePerQuestion = null)
    {
        var scalesByCode = availableScales
            .GroupBy(scale => scale.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key.ToUpperInvariant(), group => group.Single(), StringComparer.OrdinalIgnoreCase);

        var duplicateNumbers = rows
            .GroupBy(row => row.Number)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .OrderBy(number => number)
            .ToArray();

        if (duplicateNumbers.Length > 0)
            throw new AppException(
                $"Лист «Вопросы»: дублируются номера вопросов: {string.Join(", ", duplicateNumbers)}.");

        var timeBScale = GetRequiredScale(scalesByCode, Scale.CodeTimeB);
        var timeDScale = timePerQuestion is not null
            ? GetRequiredScale(scalesByCode, Scale.CodeTimeD)
            : null;

        var questions = new List<Question>();

        foreach (var row in rows)
        {
            var question = new Question
            {
                Number = row.Number,
                Text = row.Text,
                Direction = row.Direction
            };

            foreach (var scaleCode in row.ScaleCodes)
            {
                if (!scalesByCode.TryGetValue(scaleCode, out var scale))
                    throw new AppException(
                        $"Лист «Вопросы»: строка {row.RowNumber} использует неизвестную шкалу «{scaleCode}».");

                question.QuestionScales.Add(new QuestionScale
                {
                    Question = question,
                    Scale = scale,
                    ScaleId = scale.Id
                });
            }

            AddSystemScale(question, timeBScale);

            if (timeDScale is not null)
                AddSystemScale(question, timeDScale);

            foreach (var answer in row.Answers)
            {
                for (var index = 0; index < row.ScaleCodes.Count; index++)
                {
                    var scaleCode = row.ScaleCodes[index];
                    var scale = scalesByCode[scaleCode];

                    question.AnswerOptions.Add(new AnswerOption
                    {
                        Question = question,
                        Scale = scale,
                        ScaleId = scale.Id,
                        Text = answer.Text,
                        Score = answer.Scores[index]
                    });
                }
            }

            questions.Add(question);
        }

        return new BuiltQuestionModel(questions);
    }

    private static Scale GetRequiredScale(
        IReadOnlyDictionary<string, Scale> scalesByCode,
        string scaleCode)
    {
        if (scalesByCode.TryGetValue(scaleCode, out var scale))
            return scale;

        throw new AppException($"Для сборки вопросов не найдена системная шкала «{scaleCode}».");
    }

    private static void AddSystemScale(Question question, Scale scale)
    {
        if (question.QuestionScales.Any(link => link.ScaleId == scale.Id))
            return;

        question.QuestionScales.Add(new QuestionScale
        {
            Question = question,
            Scale = scale,
            ScaleId = scale.Id
        });
    }
}

internal record BuiltQuestionModel(IReadOnlyList<Question> Questions);
