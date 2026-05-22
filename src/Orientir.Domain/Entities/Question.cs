using Orientir.Domain.Enums;

namespace Orientir.Domain.Entities;

public class Question
{
    public int Id { get; set; }

    public int TestId { get; set; }

    /// <summary>Порядковый номер вопроса в тесте (уникален в рамках теста).</summary>
    public int Number { get; set; }

    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Направленность вопроса.
    /// При Negative баллы зеркально инвертируются (только если шкала одна).
    /// </summary>
    public QuestionDirection Direction { get; set; } = QuestionDirection.Positive;

    // ── Навигационные свойства ──────────────────────────────────────────
    public Test Test { get; set; } = null!;

    /// <summary>Шкалы, к которым относится этот вопрос.</summary>
    public ICollection<QuestionScale>  QuestionScales  { get; set; } = [];

    /// <summary>Варианты ответов с баллами по шкалам.</summary>
    public ICollection<AnswerOption>   AnswerOptions   { get; set; } = [];

    public ICollection<SessionAnswer>  SessionAnswers  { get; set; } = [];
}
