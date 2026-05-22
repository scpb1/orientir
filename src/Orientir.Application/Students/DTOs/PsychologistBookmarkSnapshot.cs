namespace Orientir.Application.Students.DTOs;

/// <summary>
/// Заметка и избранное психолога по учащемуся (для отображения в списке и профиле).
/// </summary>
public sealed record PsychologistBookmarkSnapshot(bool IsFavorite, string? Note);
