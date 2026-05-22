using Orientir.Application.Students.DTOs;

namespace Orientir.Application.Interfaces;

/// <summary>
/// Заметки и избранное психолога по учащимся.
/// </summary>
public interface IPsychologistStudentBookmarkRepository
{
    Task<IReadOnlyDictionary<int, PsychologistBookmarkSnapshot>> GetForStudentsAsync(
        int psychologistUserId,
        IReadOnlyCollection<int> studentUserIds,
        CancellationToken ct = default);

    Task<PsychologistBookmarkSnapshot?> GetAsync(int psychologistUserId, int studentUserId, CancellationToken ct = default);

    Task UpsertAsync(
        int psychologistUserId,
        int studentUserId,
        bool? isFavorite,
        string? note,
        CancellationToken ct = default);
}
