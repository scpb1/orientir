namespace Orientir.Domain.Entities;

/// <summary>
/// Заметка и признак избранного психолога по учащемуся (на каждую пару психолог–ученик — одна запись).
/// </summary>
public class PsychologistStudentBookmark
{
    public int PsychologistUserId { get; set; }

    public int StudentUserId { get; set; }

    /// <summary>Список избранного в кабинете психолога.</summary>
    public bool IsFavorite { get; set; }

    /// <summary>Свободная текстовая заметка (ограничение на уровне API).</summary>
    public string? Note { get; set; }

    public DateTime UpdatedAt { get; set; }

    public User Psychologist { get; set; } = null!;

    public User Student { get; set; } = null!;
}
