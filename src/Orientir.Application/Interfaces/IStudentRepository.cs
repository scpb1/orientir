using Orientir.Application.Students.DTOs;
using Orientir.Domain.Entities;

namespace Orientir.Application.Interfaces;

/// <summary>
/// Репозиторий для работы с учащимися.
/// Каждый учащийся — это связка User (Role=Student) + Student.
/// </summary>
public interface IStudentRepository
{
    /// <summary>
    /// Возвращает отфильтрованный и отсортированный список учащихся
    /// вместе с общим количеством записей (для пагинации).
    /// </summary>
    Task<(IReadOnlyList<User> Items, int TotalCount)> GetListAsync(
        StudentListFilter filter,
        int? psychologistUserIdForFavoriteFilter,
        CancellationToken ct = default);

    /// <summary>
    /// Возвращает учащегося по Id с загруженными данными Student.
    /// Возвращает <c>null</c>, если пользователь не найден или не является учащимся.
    /// </summary>
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Общее количество учащихся в системе.</summary>
    Task<int> CountAsync(CancellationToken ct = default);

    /// <summary>Удаляет учащегося и все его данные (каскадно через БД).</summary>
    Task DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>Удаляет группу учащихся по списку Id.</summary>
    Task DeleteManyAsync(IEnumerable<int> ids, CancellationToken ct = default);

    Task<bool> DuplicateProfileExistsAsync(
        string fullName,
        DateOnly birthDate,
        int enrollmentYear,
        char classLetter,
        CancellationToken ct = default);
}
