namespace Orientir.Domain.Entities;

/// <summary>
/// Итоговый балл по одной шкале за одну сессию.
/// Рассчитывается при вызове /finish и сохраняется навсегда.
/// </summary>
public class ScaleScore
{
    public int Id { get; set; }

    public int SessionId { get; set; }

    public int ScaleId { get; set; }

    /// <summary>Основной балл по шкале.</summary>
    public decimal Score { get; set; }

    /// <summary>
    /// Вторичный балл риска по шкале.
    /// Суммируется в шкалу РИСК по всем проверкам.
    /// </summary>
    public decimal RiskScore { get; set; } = 0;

    // ── Навигационные свойства ──────────────────────────────────────────
    public TestSession Session { get; set; } = null!;
    public Scale       Scale   { get; set; } = null!;
}
