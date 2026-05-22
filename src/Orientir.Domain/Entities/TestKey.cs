using Orientir.Domain.Enums;

namespace Orientir.Domain.Entities;

/// <summary>
/// Строка ключа теста — описывает одну интерпретацию результата.
/// </summary>
public class TestKey
{
    public int Id { get; set; }

    public int TestId { get; set; }

    /// <summary>Порядковый номер проверки. Уникален в рамках теста.</summary>
    public int CheckNumber { get; set; }

    /// <summary>Название проверки, отображается в интерфейсе.</summary>
    public string CheckName { get; set; } = string.Empty;

    /// <summary>Показывать ли результат психологу.</summary>
    public bool ShowInResult { get; set; } = true;

    public CheckType CheckType { get; set; }

    /// <summary>
    /// Параметр, соответствующий типу:
    /// • Scale         → код шкалы (напр. «ОСН»)
    /// • Formula       → арифметическое выражение (напр. «ОСН + [1] * 2»)
    /// • SumOfScales   → коды шкал через запятую (напр. «ОСН,Т,Г»)
    /// • ComplexCondition → логическое выражение (напр. «Т* = 1 и Г = 25»)
    /// </summary>
    public string Parameter { get; set; } = string.Empty;

    /// <summary>Нижняя граница баллов. null только для ComplexCondition.</summary>
    public decimal? ScoreLow { get; set; }

    /// <summary>Верхняя граница баллов. null только для ComplexCondition.</summary>
    public decimal? ScoreHigh { get; set; }

    /// <summary>Ограничение по полу. Any — без ограничений.</summary>
    public Gender Gender { get; set; } = Gender.Any;

    public int MinAge { get; set; } = 0;
    public int MaxAge { get; set; } = 99;

    /// <summary>Текст интерпретации для психолога.</summary>
    public string Interpretation { get; set; } = string.Empty;

    /// <summary>
    /// Визуальный приоритет результата:
    /// 0 — Норма (серый), 1 — Мониторинг (голубой),
    /// 2 — Требует внимания (оранжевый), 3 — Зона риска (красный).
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>Цвет в формате #XXXXXX. null — берётся цвет по умолчанию для приоритета.</summary>
    public string? Color { get; set; }

    /// <summary>
    /// Вторичный балл риска для этой проверки.
    /// Суммируется в шкалу РИСК. 0 — риск не учитывается.
    /// </summary>
    public decimal Risk { get; set; } = 0;

    // ── Навигационные свойства ──────────────────────────────────────────
    public Test Test { get; set; } = null!;
}
