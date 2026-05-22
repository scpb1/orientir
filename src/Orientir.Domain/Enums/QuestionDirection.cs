namespace Orientir.Domain.Enums;

public enum QuestionDirection
{
    /// <summary>Баллы начисляются в исходном порядке.</summary>
    Positive,

    /// <summary>Баллы зеркально инвертируются (только при одной шкале у вопроса).</summary>
    Negative
}
