using Orientir.Application.Common.Exceptions;
using Orientir.Application.Results.DTOs;
using Orientir.Application.Sessions.Services;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Application.Results.Services;

/// <summary>
/// Собирает детальный DTO результата на основе сохранённой завершённой сессии.
/// </summary>
public interface IResultDetailsBuilder
{
    ResultDetailsDto Build(TestSession session);
}

internal sealed class ResultDetailsBuilder(
    ITestKeyActualScoreEvaluator evaluator) : IResultDetailsBuilder
{
    public ResultDetailsDto Build(TestSession session)
    {
        if (session.FinishedAt is null)
            throw new AppException("Нельзя получить детальный результат по незавершённой сессии.");

        var studentProfile = session.Student.Student
            ?? throw new AppException($"Для сессии {session.Id} не загружен профиль учащегося.");

        var calculation = BuildCalculation(session);
        var isPotentiallyUnreliable = IsPotentiallyUnreliable(session, calculation);
        var scaleNamesByCode = BuildScaleNamesByCode(session);

        var resultScales = session.Test.TestKeys
            .GroupBy(key => key.CheckNumber)
            .OrderBy(group => group.Key)
            .Select(group => BuildScaleDto(group, session, calculation, scaleNamesByCode))
            .Where(dto => dto is not null)
            .Cast<ResultScaleDto>()
            .ToArray();

        return new ResultDetailsDto(
            session.Id,
            session.TestId,
            session.Test.Name,
            session.StartedAt,
            session.FinishedAt.Value,
            session.IsChecked,
            isPotentiallyUnreliable,
            isPotentiallyUnreliable ? "Результаты могут быть недостоверны!" : null,
            new ResultStudentDto(
                session.StudentId,
                session.Student.FullName,
                $"{studentProfile.CurrentClass}{studentProfile.ClassLetter}",
                studentProfile.CurrentAge,
                studentProfile.Gender),
            resultScales);
    }

    private ResultScaleDto? BuildScaleDto(
        IGrouping<int, TestKey> group,
        TestSession session,
        SessionCalculationResult calculation,
        IReadOnlyDictionary<string, string> scaleNamesByCode)
    {
        var orderedKeys = group.OrderBy(key => key.ScoreLow ?? decimal.MinValue).ToArray();
        var baseKey = orderedKeys[0];
        var actualScore = evaluator.Evaluate(baseKey, calculation);
        var matchedKey = orderedKeys.FirstOrDefault(key => IsMatched(key, session, calculation));

        if (matchedKey is null || !matchedKey.ShowInResult)
            return null;

        var scaleCodes = ResolveScaleCodesForCheck(baseKey, calculation);
        var scaleDisplayName = ResolveScaleDisplayName(baseKey, calculation, scaleNamesByCode);
        var interpretationColor = string.IsNullOrWhiteSpace(matchedKey.Color)
            ? null
            : matchedKey.Color.Trim();
        return new ResultScaleDto(
            group.Key,
            baseKey.CheckName,
            scaleDisplayName,
            baseKey.ShowInResult,
            actualScore,
            matchedKey.Interpretation,
            matchedKey.Priority,
            interpretationColor,
            BuildQuestionDtos(baseKey, session, calculation, scaleCodes),
            BuildScoreBands(group, session));
    }

    private IReadOnlyList<ResultScoreBandDto> BuildScoreBands(IGrouping<int, TestKey> group, TestSession session)
    {
        var student = session.Student.Student
            ?? throw new AppException($"Для сессии {session.Id} не загружен профиль учащегося.");

        return group
            .Where(key => IsApplicableToStudent(key, student))
            .Where(key => key.CheckType == CheckType.Scale && key.ScoreLow.HasValue && key.ScoreHigh.HasValue)
            .OrderBy(key => key.ScoreLow)
            .Select(key => new ResultScoreBandDto(key.ScoreLow!.Value, key.ScoreHigh!.Value, key.CheckName.Trim()))
            .ToArray();
    }

    private static IReadOnlyDictionary<string, string> BuildScaleNamesByCode(TestSession session)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var question in session.Test.Questions)
        {
            foreach (var option in question.AnswerOptions.Where(o => o.Scale is not null))
            {
                var scale = option.Scale!;
                dict.TryAdd(scale.Code, scale.Name);
            }
        }

        foreach (var score in session.ScaleScores.Where(s => s.Scale is not null))
        {
            var scale = score.Scale!;
            dict.TryAdd(scale.Code, scale.Name);
        }

        return dict;
    }

    /// <summary>
    /// Подпись шкал для вкладки: имена из справочника по кодам из параметра проверки.
    /// </summary>
    private static string ResolveScaleDisplayName(
        TestKey baseKey,
        SessionCalculationResult calculation,
        IReadOnlyDictionary<string, string> scaleNamesByCode)
    {
        string ResolveCode(string code)
        {
            var trimmed = code.Trim();
            return scaleNamesByCode.TryGetValue(trimmed, out var name) ? name : trimmed;
        }

        switch (baseKey.CheckType)
        {
            case CheckType.Scale:
                return string.IsNullOrWhiteSpace(baseKey.Parameter)
                    ? baseKey.CheckName
                    : ResolveCode(baseKey.Parameter);
            case CheckType.SumOfScales:
                var parts = baseKey.Parameter
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Select(ResolveCode)
                    .Where(s => s.Length > 0)
                    .ToArray();
                return parts.Length > 0 ? string.Join(", ", parts) : baseKey.CheckName;
            case CheckType.Formula:
                var codes = calculation.KnownScaleCodes
                    .Where(code => baseKey.Parameter.Contains(code, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(code => code, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                return codes.Length > 0 ? string.Join(", ", codes.Select(ResolveCode)) : baseKey.CheckName;
            default:
                return baseKey.CheckName;
        }
    }

    private bool IsMatched(TestKey key, TestSession session, SessionCalculationResult calculation)
    {
        var student = session.Student.Student
            ?? throw new AppException($"Для сессии {session.Id} не загружен профиль учащегося.");

        if (!IsApplicableToStudent(key, student))
            return false;

        var actualScore = evaluator.Evaluate(key, calculation);

        return key.CheckType == CheckType.ComplexCondition
            ? actualScore > 0m
            : key.ScoreLow.HasValue &&
              key.ScoreHigh.HasValue &&
              actualScore >= key.ScoreLow.Value &&
              actualScore <= key.ScoreHigh.Value;
    }

    private static bool IsApplicableToStudent(TestKey key, Student student)
    {
        var genderAllowed = key.Gender == Gender.Any || key.Gender == student.Gender;
        var age = student.CurrentAge;
        return genderAllowed && age >= key.MinAge && age <= key.MaxAge;
    }

    private static SessionCalculationResult BuildCalculation(TestSession session)
    {
        var questionScores = BuildQuestionScoresByNumber(session);
        var scoresByCode = session.ScaleScores
            .Where(score => score.Scale is not null)
            .ToDictionary(score => score.Scale.Code, score => score.Score, StringComparer.OrdinalIgnoreCase);
        var knownScaleCodes = session.Test.Questions
            .SelectMany(question => question.AnswerOptions)
            .Where(option => option.Scale is not null)
            .Select(option => option.Scale!.Code)
            .Concat(session.ScaleScores.Where(score => score.Scale is not null).Select(score => score.Scale.Code))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new SessionCalculationResult(
            session.ScaleScores.ToArray(),
            scoresByCode,
            questionScores,
            knownScaleCodes,
            BuildRiskScoresByCode(session));
    }

    private static IReadOnlyDictionary<int, decimal> BuildQuestionScoresByNumber(TestSession session)
    {
        var questionsById = session.Test.Questions.ToDictionary(question => question.Id);
        var totals = new Dictionary<int, decimal>();

        foreach (var answer in session.SessionAnswers)
        {
            if (!questionsById.TryGetValue(answer.QuestionId, out var question))
                throw new AppException($"Для сессии {session.Id} не найден вопрос с Id={answer.QuestionId}.");

            var selectedOption = question.AnswerOptions.FirstOrDefault(option => option.Id == answer.AnswerOptionId)
                ?? throw new AppException($"Для сессии {session.Id} не найден выбранный вариант ответа с Id={answer.AnswerOptionId}.");

            var selectedText = selectedOption.Text;
            totals[question.Number] = question.AnswerOptions
                .Where(option => string.Equals(option.Text, selectedText, StringComparison.Ordinal))
                .Sum(option => option.Score);
        }

        return totals;
    }

    private static IReadOnlyDictionary<string, decimal> BuildRiskScoresByCode(TestSession session) =>
        session.ScaleScores
            .Where(score => score.Scale is not null && score.RiskScore != 0m)
            .ToDictionary(score => score.Scale.Code, score => score.RiskScore, StringComparer.OrdinalIgnoreCase);

    private IReadOnlyList<ResultQuestionDto> BuildQuestionDtos(
        TestKey key,
        TestSession session,
        SessionCalculationResult calculation,
        IReadOnlyCollection<string> scaleCodes)
    {
        var questionsById = session.Test.Questions.ToDictionary(question => question.Id);
        var questionNumbers = session.Test.Questions
            .Select(question => question.Number)
            .Distinct()
            .ToArray();

        var hasPerQuestionScale = scaleCodes.Count > 0 &&
            session.Test.Questions.Any(q => QuestionMatchesScaleCodes(q, scaleCodes));

        return session.SessionAnswers
            .OrderBy(answer => questionsById[answer.QuestionId].Number)
            .Where(answer =>
            {
                if (!hasPerQuestionScale)
                    return true;

                var question = questionsById[answer.QuestionId];
                return QuestionMatchesScaleCodes(question, scaleCodes);
            })
            .Select(answer =>
            {
                var question = questionsById[answer.QuestionId];
                var selectedOption = question.AnswerOptions.FirstOrDefault(option => option.Id == answer.AnswerOptionId)
                    ?? throw new AppException($"Для сессии {session.Id} не найден выбранный вариант ответа с Id={answer.AnswerOptionId}.");

                var localCalculation = BuildQuestionLocalCalculation(
                    session,
                    answer,
                    question,
                    calculation,
                    questionNumbers);

                return new ResultQuestionDto(
                    question.Number,
                    question.Text,
                    selectedOption.Text,
                    ResolveQuestionScore(key, localCalculation),
                    BuildWarning(session, answer));
            })
            .ToArray();
    }

    /// <summary>
    /// Коды шкал, по которым строится проверка — для отбора вопросов в блоке результата.
    /// </summary>
    private static IReadOnlyList<string> ResolveScaleCodesForCheck(TestKey key, SessionCalculationResult calculation)
    {
        switch (key.CheckType)
        {
            case CheckType.Scale:
                return string.IsNullOrWhiteSpace(key.Parameter)
                    ? []
                    : new[] { key.Parameter.Trim() };
            case CheckType.SumOfScales:
                return key.Parameter
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .ToArray();
            case CheckType.Formula:
                return calculation.KnownScaleCodes
                    .Where(code => key.Parameter.Contains(code, StringComparison.OrdinalIgnoreCase))
                    .ToArray();
            default:
                return [];
        }
    }

    private static bool QuestionMatchesScaleCodes(Question question, IReadOnlyCollection<string> codes)
    {
        if (codes.Count == 0)
            return true;

        if (question.QuestionScales is { Count: > 0 } links)
            return links.Any(link =>
                codes.Any(code => string.Equals(link.Scale.Code, code, StringComparison.OrdinalIgnoreCase)));

        return question.AnswerOptions.Any(option =>
            option.Scale is not null &&
            codes.Any(code => string.Equals(option.Scale.Code, code, StringComparison.OrdinalIgnoreCase)));
    }

    private decimal? ResolveQuestionScore(TestKey key, SessionCalculationResult localCalculation)
    {
        if (key.CheckType == CheckType.ComplexCondition)
            return null;

        return evaluator.Evaluate(key, localCalculation);
    }

    private static SessionCalculationResult BuildQuestionLocalCalculation(
        TestSession session,
        SessionAnswer answer,
        Question question,
        SessionCalculationResult globalCalculation,
        IReadOnlyCollection<int> questionNumbers)
    {
        var selectedOption = question.AnswerOptions.FirstOrDefault(option => option.Id == answer.AnswerOptionId)
            ?? throw new AppException($"Для сессии {session.Id} не найден выбранный вариант ответа с Id={answer.AnswerOptionId}.");

        var selectedText = selectedOption.Text;
        var selectedLogicalOptions = question.AnswerOptions
            .Where(option => string.Equals(option.Text, selectedText, StringComparison.Ordinal))
            .ToArray();

        var localScoresByCode = selectedLogicalOptions
            .Where(option => option.Scale is not null)
            .GroupBy(option => option.Scale.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(option => option.Score),
                StringComparer.OrdinalIgnoreCase);

        var questionTotal = selectedLogicalOptions.Sum(option => option.Score);
        var localQuestionScores = questionNumbers.ToDictionary(
            number => number,
            number => number == question.Number ? questionTotal : 0m);

        return new SessionCalculationResult(
            [],
            localScoresByCode,
            localQuestionScores,
            globalCalculation.KnownScaleCodes,
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase));
    }

    private static string? BuildWarning(TestSession session, SessionAnswer answer)
    {
        var warnings = new List<string>();

        if (answer.AnsweredInSec < 2m)
            warnings.Add($"Ребёнок ответил на вопрос слишком быстро ({FormatSeconds(answer.AnsweredInSec)} сек)");

        if (session.Test.EffectiveTimeLimit.HasValue && answer.AnsweredInSec > session.Test.EffectiveTimeLimit.Value)
            warnings.Add($"Ребёнок отвечал на вопрос слишком долго ({FormatSeconds(answer.AnsweredInSec)} сек)");

        return warnings.Count == 0
            ? null
            : string.Join("; ", warnings);
    }

    private static bool IsPotentiallyUnreliable(TestSession session, SessionCalculationResult calculation)
    {
        var totalQuestions = session.Test.Questions.Count;
        if (totalQuestions == 0)
            return false;

        var threshold = totalQuestions * 0.3m;
        var timeB = calculation.ScoresByCode.GetValueOrDefault(Scale.CodeTimeB, 0m);
        var timeD = calculation.ScoresByCode.GetValueOrDefault(Scale.CodeTimeD, 0m);

        if (timeB > threshold || timeD > threshold)
            return true;

        // Дополнительно: подозрительно короткая общая длительность (например, весь тест за секунды),
        // даже если порог по шкале ВРЕМЯ_Б не перевышен из‑за округлений или доли «быстрых» ответов ≤30%.
        if (session.FinishedAt is { } finished)
        {
            var wallSec = (decimal)(finished - session.StartedAt).TotalSeconds;
            var minPlausibleWallSec = Math.Max(3m, totalQuestions * 0.35m);
            if (wallSec < minPlausibleWallSec)
                return true;
        }

        // Запасной критерий по сырым ответам (если шкалы ВРЕМЯ_* в БД не совпали с расчётом или EF «склеил» строки без SplitQuery).
        if (AnswersIndicateUnreliableTiming(session, threshold))
            return true;

        return false;
    }

    /// <summary>
    /// Дублирует правила SessionScoreCalculator по времени ответа, не опираясь только на сохранённые ScaleScores.
    /// </summary>
    private static bool AnswersIndicateUnreliableTiming(TestSession session, decimal threshold)
    {
        var fast = session.SessionAnswers.Count(a => a.AnsweredInSec < 2m);
        if (fast > threshold)
            return true;

        if (session.Test.EffectiveTimeLimit is { } limit)
        {
            var slow = session.SessionAnswers.Count(a => a.AnsweredInSec > limit);
            if (slow > threshold)
                return true;
        }

        return false;
    }

    private static string FormatSeconds(decimal value) =>
        value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
}
