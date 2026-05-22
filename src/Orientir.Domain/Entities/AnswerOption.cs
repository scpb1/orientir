namespace Orientir.Domain.Entities;

/// <summary>
/// Вариант ответа на вопрос для конкретной шкалы.
/// Одна запись = один вариант ответа × одна шкала.
/// Если вопрос относится к 3 шкалам и имеет 4 варианта ответа → 12 записей.
/// </summary>
public class AnswerOption
{
    public int Id { get; set; }

    public int QuestionId { get; set; }

    /// <summary>Шкала, по которой начисляется балл за этот ответ.</summary>
    public int ScaleId { get; set; }

    /// <summary>Текст варианта ответа (например: «Да», «Нет», «Иногда»).</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Балл, начисляемый за выбор этого варианта по данной шкале.</summary>
    public decimal Score { get; set; }

    // ── Навигационные свойства ──────────────────────────────────────────
    public Question Question { get; set; } = null!;
    public Scale    Scale    { get; set; } = null!;

    public ICollection<SessionAnswer> SessionAnswers { get; set; } = [];
}
