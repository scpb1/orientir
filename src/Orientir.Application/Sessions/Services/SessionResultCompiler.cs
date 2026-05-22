using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Application.Sessions.Services;

/// <summary>
/// Дополняет базовый расчёт совпадениями ключей и риском.
/// </summary>
public interface ISessionResultCompiler
{
    IReadOnlyCollection<ScaleScore> Compile(
        TestSession session,
        SessionCalculationResult basicCalculation,
        IReadOnlyDictionary<string, Scale> scalesByCode);
}

public sealed class SessionResultCompiler(ITestKeyActualScoreEvaluator evaluator) : ISessionResultCompiler
{
    public IReadOnlyCollection<ScaleScore> Compile(
        TestSession session,
        SessionCalculationResult basicCalculation,
        IReadOnlyDictionary<string, Scale> scalesByCode)
    {
        var student = session.Student.Student
            ?? throw new InvalidOperationException("Для расчёта результатов не загружены данные учащегося.");

        var scaleIdByCode = session.Test.Questions
            .SelectMany(question => question.AnswerOptions)
            .Where(option => option.Scale is not null)
            .Select(option => option.Scale!)
            .Concat(scalesByCode.Values)
            .GroupBy(scale => scale.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key.ToUpperInvariant(), group => group.First().Id, StringComparer.OrdinalIgnoreCase);

        var riskByCode = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        decimal orphanRisk = 0m;

        foreach (var key in session.Test.TestKeys.OrderBy(key => key.CheckNumber))
        {
            if (!IsApplicableToStudent(key, student))
                continue;

            var currentCalculation = basicCalculation with
            {
                RiskScoresByCode = new Dictionary<string, decimal>(riskByCode, StringComparer.OrdinalIgnoreCase)
            };

            var actual = evaluator.Evaluate(key, currentCalculation);
            var matched = key.CheckType == CheckType.ComplexCondition
                ? actual != 0m
                : key.ScoreLow <= actual && actual <= key.ScoreHigh;

            if (!matched || key.Risk <= 0m)
                continue;

            var targetCodes = ResolveRiskTargetCodes(key).ToArray();
            if (targetCodes.Length == 0)
            {
                orphanRisk += key.Risk;
                continue;
            }

            foreach (var code in targetCodes)
            {
                if (!scaleIdByCode.ContainsKey(code))
                {
                    orphanRisk += key.Risk;
                    continue;
                }

                if (riskByCode.TryGetValue(code, out var current))
                    riskByCode[code] = current + key.Risk;
                else
                    riskByCode[code] = key.Risk;
            }
        }

        var finalScores = basicCalculation.ScaleScores
            .ToDictionary(score => score.ScaleId, score => new ScaleScore
            {
                SessionId = score.SessionId,
                ScaleId = score.ScaleId,
                Score = score.Score,
                RiskScore = score.RiskScore
            });

        foreach (var (code, risk) in riskByCode)
        {
            if (!scaleIdByCode.TryGetValue(code, out var scaleId))
                continue;

            if (!finalScores.TryGetValue(scaleId, out var scaleScore))
            {
                scaleScore = new ScaleScore
                {
                    SessionId = session.Id,
                    ScaleId = scaleId,
                    Score = 0m,
                    RiskScore = 0m
                };
                finalScores.Add(scaleId, scaleScore);
            }

            scaleScore.RiskScore += risk;
        }

        var totalRisk = riskByCode.Values.Sum() + orphanRisk;
        if (totalRisk > 0m && scalesByCode.TryGetValue(Scale.CodeRisk, out var riskScale))
        {
            if (!finalScores.TryGetValue(riskScale.Id, out var riskScaleScore))
            {
                riskScaleScore = new ScaleScore
                {
                    SessionId = session.Id,
                    ScaleId = riskScale.Id
                };
                finalScores.Add(riskScale.Id, riskScaleScore);
            }

            riskScaleScore.Score = totalRisk;
        }

        return finalScores.Values.ToList();
    }

    private static bool IsApplicableToStudent(TestKey key, Student student)
    {
        var genderAllowed = key.Gender == Gender.Any || key.Gender == student.Gender;
        var age = student.CurrentAge;
        return genderAllowed && age >= key.MinAge && age <= key.MaxAge;
    }

    private static IEnumerable<string> ResolveRiskTargetCodes(TestKey key)
    {
        return key.CheckType switch
        {
            CheckType.Scale => [key.Parameter.Trim().ToUpperInvariant()],
            CheckType.SumOfScales => key.Parameter
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(code => code.ToUpperInvariant()),
            _ => []
        };
    }
}
