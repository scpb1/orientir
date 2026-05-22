namespace Orientir.Domain.Enums;

public enum CheckType
{
    /// <summary>Считает сумму баллов по конкретной шкале.</summary>
    Scale,

    /// <summary>Вычисляет выражение из кодов шкал, номеров вопросов и арифметики.</summary>
    Formula,

    /// <summary>Сумма баллов по нескольким шкалам.</summary>
    SumOfScales,

    /// <summary>Логическое условие вида «Т* = 1 и Г = 25». Границы баллов игнорируются.</summary>
    ComplexCondition
}
