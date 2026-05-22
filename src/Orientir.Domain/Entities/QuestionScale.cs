namespace Orientir.Domain.Entities;

/// <summary>
/// Связь многие-ко-многим между Question и Scale.
/// Каждая запись означает: «этот вопрос относится к этой шкале».
/// </summary>
public class QuestionScale
{
    public int QuestionId { get; set; }
    public int ScaleId    { get; set; }

    public Question Question { get; set; } = null!;
    public Scale    Scale    { get; set; } = null!;
}
