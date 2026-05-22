using Orientir.Domain.Enums;

namespace Orientir.Domain.Entities;

public class Test
{
    public int Id { get; set; }

    /// <summary>Уникальное название теста.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Уникальный 6-значный код доступа [A-Z0-9].
    /// Генерируется автоматически при создании теста.
    /// </summary>
    public string AccessCode { get; set; } = string.Empty;

    /// <summary>Психолог-владелец.</summary>
    public int OwnerId { get; set; }

    public string? Description { get; set; }

    public TestMode Mode { get; set; }

    /// <summary>
    /// Максимально допустимое время на вопрос в секундах.
    /// null  — ограничения нет (вариант «Нет»).
    /// 0     — используется значение по умолчанию 30 сек (вариант «По умолчанию»).
    /// > 0   — конкретное значение.
    /// </summary>
    public int? TimePerQuestion { get; set; }

    public int MinAge { get; set; } = 0;
    public int MaxAge { get; set; } = 99;

    /// <summary>Ограничение по полу. Any — доступно всем.</summary>
    public Gender Gender { get; set; } = Gender.Any;

    // ── Вспомогательное свойство ────────────────────────────────────────

    /// <summary>Реальный лимит времени в секундах (с учётом значения «По умолчанию»).</summary>
    public int? EffectiveTimeLimit =>
        TimePerQuestion switch
        {
            null  => null,
            0     => 30,
            var t => t
        };

    // ── Навигационные свойства ──────────────────────────────────────────
    public User Owner { get; set; } = null!;

    public ICollection<Question>    Questions    { get; set; } = [];
    public ICollection<TestKey>     TestKeys     { get; set; } = [];
    public ICollection<TestSession> TestSessions { get; set; } = [];
}
