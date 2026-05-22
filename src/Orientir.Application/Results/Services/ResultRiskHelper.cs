using System.Linq;
using Orientir.Application.Results.DTOs;
using Orientir.Domain.Entities;

namespace Orientir.Application.Results.Services;

internal static class ResultRiskHelper
{
    /// <summary>
    /// Есть ли хотя бы одна отображаемая шкала с повышенным приоритетом (1–4): «Нужна поддержка» и «Зоны риска».
    /// </summary>
    public static bool HasElevatedRisk(ResultDetailsDto details) =>
        details.Scales.Any(s => s.ShowInResult && s.Priority is >= 1 and <= 4);

    /// <summary>
    /// При finish сохранены ненулевые вклады в риск по шкалам (например РИСК), даже если ни один TestKey
    /// не «попал» в интерпретацию из‑за возраста/пола границ ключа.
    /// </summary>
    public static bool HasStoredRiskSignal(TestSession session) =>
        session.ScaleScores.Any(ss => ss.RiskScore > 0m);

    /// <summary>
    /// Учитывать сессию как «рисковую» для зон риска и виджетов.
    /// </summary>
    public static bool CountsAsElevatedRisk(ResultDetailsDto details, TestSession session) =>
        HasElevatedRisk(details) || HasStoredRiskSignal(session);
}
