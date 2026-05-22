namespace Orientir.Domain.Entities;

public class Scale
{
    public int Id { get; set; }

    /// <summary>Буквенный короткий код (ОСН, ВРЕМЯ_Б, ВРЕМЯ_Д, РИСК, ...).</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Системные шкалы нельзя удалить или изменить.</summary>
    public bool IsSystem { get; set; }

    // ── Системные коды ──────────────────────────────────────────────────
    public const string CodeOsn      = "ОСН";
    public const string CodeTimeB    = "ВРЕМЯ_Б";
    public const string CodeTimeD    = "ВРЕМЯ_Д";
    public const string CodeRisk     = "РИСК";

    // ── Навигационные свойства ──────────────────────────────────────────
    public ICollection<QuestionScale> QuestionScales { get; set; } = [];
    public ICollection<AnswerOption>  AnswerOptions  { get; set; } = [];
    public ICollection<ScaleScore>    ScaleScores    { get; set; } = [];
}
