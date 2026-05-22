using Orientir.Domain.Entities;

namespace Orientir.Application.Results.Services;

/// <summary>
/// Общие правила «подозрительного» времени по сырым ответам (без повторения логики из Build).
/// </summary>
internal static class SessionTimingAlertHelper
{
    /// <summary>
    /// Хотя бы один ответ быстрее 2 с или дольше лимита на вопрос.
    /// </summary>
    public static bool HasAnyPerAnswerTimingAlert(TestSession session)
    {
        foreach (var answer in session.SessionAnswers)
        {
            if (answer.AnsweredInSec < 2m)
                return true;

            if (session.Test.EffectiveTimeLimit is { } limit && answer.AnsweredInSec > limit)
                return true;
        }

        return false;
    }
}
