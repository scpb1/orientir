namespace Orientir.Domain.Entities;

/// <summary>
/// Ответ учащегося на конкретный вопрос в рамках сессии.
/// Хранит сырые данные — баллы рассчитываются при /finish.
/// </summary>
public class SessionAnswer
{
    public int Id { get; set; }

    public int SessionId { get; set; }

    public int QuestionId { get; set; }

    /// <summary>Выбранный вариант ответа.</summary>
    public int AnswerOptionId { get; set; }

    /// <summary>
    /// Время ответа в секундах.
    /// Используется для расчёта ВРЕМЯ_Б (< 2 с) и ВРЕМЯ_Д (> max_time).
    /// </summary>
    public decimal AnsweredInSec { get; set; }

    // ── Навигационные свойства ──────────────────────────────────────────
    public TestSession   Session      { get; set; } = null!;
    public Question      Question     { get; set; } = null!;
    public AnswerOption  AnswerOption { get; set; } = null!;
}
