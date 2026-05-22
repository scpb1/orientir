using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Entities;

namespace Orientir.Application.Sessions.Services;

/// <summary>
/// Базовый калькулятор результатов сессии: основные шкалы и системные ВРЕМЯ_Б/ВРЕМЯ_Д.
/// </summary>
public interface ISessionScoreCalculator
{
    SessionCalculationResult CalculateBasic(
        TestSession session,
        IReadOnlyDictionary<string, Scale> scalesByCode);
}

public sealed class SessionScoreCalculator : ISessionScoreCalculator
{
    public SessionCalculationResult CalculateBasic(
        TestSession session,
        IReadOnlyDictionary<string, Scale> scalesByCode)
    {
        var questionsById = session.Test.Questions.ToDictionary(question => question.Id);

        var totalQuestions = session.Test.Questions.Count;
        var answeredQuestions = session.SessionAnswers.Count;

        if (answeredQuestions != totalQuestions)
        {
            var missing = totalQuestions - answeredQuestions;
            throw new AppException($"Нельзя завершить тест, пока не получены ответы на все вопросы. Пропущено вопросов: {missing} из {totalQuestions}.");
        }

        if (session.SessionAnswers.GroupBy(answer => answer.QuestionId).Any(group => group.Count() > 1))
            throw new AppException("Сессия содержит дублирующиеся ответы по одному и тому же вопросу.");

        if (!scalesByCode.TryGetValue(Scale.CodeTimeB, out var timeBScale))
            throw new AppException("В системе не найдена шкала ВРЕМЯ_Б.");

        var hasTimeLimit = session.Test.EffectiveTimeLimit.HasValue;
        var scaleTotals = new Dictionary<int, decimal>();
        var questionTotals = new Dictionary<int, decimal>();
        var knownScaleCodes = session.Test.Questions
            .SelectMany(question => question.AnswerOptions)
            .Select(option => option.Scale?.Code)
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Cast<string>()
            .Concat(scalesByCode.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var answer in session.SessionAnswers)
        {
            if (!questionsById.TryGetValue(answer.QuestionId, out var question))
                throw new AppException($"Не найден вопрос с Id={answer.QuestionId} для текущей сессии.");

            var selectedOption = question.AnswerOptions.FirstOrDefault(option => option.Id == answer.AnswerOptionId)
                ?? throw new AppException($"Не найден выбранный вариант ответа с Id={answer.AnswerOptionId}.");

            var selectedText = selectedOption.Text;
            var selectedLogicalOptions = question.AnswerOptions
                .Where(option => string.Equals(option.Text, selectedText, StringComparison.Ordinal))
                .ToList();

            decimal questionTotal = 0m;
            foreach (var logicalOption in selectedLogicalOptions)
            {
                Add(scaleTotals, logicalOption.ScaleId, logicalOption.Score);
                questionTotal += logicalOption.Score;
            }

            questionTotals[question.Number] = questionTotal;

            if (answer.AnsweredInSec < 2m)
                Add(scaleTotals, timeBScale.Id, 1m);

            if (hasTimeLimit)
            {
                if (!scalesByCode.TryGetValue(Scale.CodeTimeD, out var timeDScale))
                    throw new AppException("В системе не найдена шкала ВРЕМЯ_Д.");

                if (answer.AnsweredInSec > session.Test.EffectiveTimeLimit!.Value)
                    Add(scaleTotals, timeDScale.Id, 1m);
            }
        }

        var scaleScores = scaleTotals
            .Where(item => item.Value != 0m)
            .Select(item => new ScaleScore
            {
                SessionId = session.Id,
                ScaleId = item.Key,
                Score = item.Value,
                RiskScore = 0m
            })
            .ToList();

        var allKnownScales = session.Test.Questions
            .SelectMany(question => question.AnswerOptions)
            .Where(option => option.Scale is not null)
            .Select(option => option.Scale!)
            .Concat(scalesByCode.Values)
            .GroupBy(scale => scale.Id)
            .Select(group => group.First());

        var scoresByCode = allKnownScales
            .Where(scale => scaleTotals.ContainsKey(scale.Id))
            .ToDictionary(
                scale => scale.Code,
                scale => scaleTotals[scale.Id],
                StringComparer.OrdinalIgnoreCase);

        return new SessionCalculationResult(
            scaleScores,
            scoresByCode,
            questionTotals,
            knownScaleCodes,
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase));
    }

    private static void Add(IDictionary<int, decimal> dictionary, int scaleId, decimal value)
    {
        if (dictionary.TryGetValue(scaleId, out var current))
            dictionary[scaleId] = current + value;
        else
            dictionary[scaleId] = value;
    }
}

public sealed record SessionCalculationResult(
    IReadOnlyList<ScaleScore> ScaleScores,
    IReadOnlyDictionary<string, decimal> ScoresByCode,
    IReadOnlyDictionary<int, decimal> QuestionScoresByNumber,
    IReadOnlyCollection<string> KnownScaleCodes,
    IReadOnlyDictionary<string, decimal> RiskScoresByCode);
