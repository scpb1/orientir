namespace Orientir.Domain.Entities;

/// <summary>
/// Факт прохождения теста конкретным учащимся.
/// Создаётся при начале теста, завершается при вызове /finish.
/// Незавершённые сессии хранятся временно и не имеют ScaleScores.
/// </summary>
public class TestSession
{
    public int Id { get; set; }

    public int TestId { get; set; }

    public int StudentId { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? FinishedAt { get; set; }

    /// <summary>
    /// Флаг «Проверено» — психолог отметил, что просмотрел результат.
    /// Такие результаты скрываются из виджета и последних результатов,
    /// но остаются в профиле ученика и на странице теста.
    /// </summary>
    public bool IsChecked { get; set; } = false;

    // ── Навигационные свойства ──────────────────────────────────────────
    public Test              Test           { get; set; } = null!;
    public User              Student        { get; set; } = null!;
    public ICollection<SessionAnswer> SessionAnswers { get; set; } = [];
    public ICollection<ScaleScore>    ScaleScores    { get; set; } = [];
}
