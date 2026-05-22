using Orientir.Domain.Entities;

namespace Orientir.Application.Interfaces;

/// <summary>
/// Репозиторий для работы с тестами психолога.
/// </summary>
public interface ITestRepository
{
    /// <summary>
    /// Возвращает список тестов указанного психолога с необязательным поиском по названию.
    /// </summary>
    Task<IReadOnlyList<Test>> GetListByOwnerAsync(
        int ownerId,
        string? search = null,
        CancellationToken ct = default);

    /// <summary>
    /// Возвращает тест по Id, если он принадлежит указанному психологу.
    /// </summary>
    Task<Test?> GetByIdAsync(int id, int ownerId, CancellationToken ct = default);

    /// <summary>
    /// Возвращает вопросы теста, если тест принадлежит указанному психологу.
    /// </summary>
    Task<IReadOnlyList<Question>> GetQuestionsAsync(
        int testId,
        int ownerId,
        CancellationToken ct = default);

    /// <summary>
    /// Проверяет, существует ли уже тест с таким названием.
    /// </summary>
    Task<bool> NameExistsAsync(
        string name,
        int? excludingTestId = null,
        CancellationToken ct = default);

    /// <summary>
    /// Проверяет, занят ли код доступа другим тестом.
    /// </summary>
    Task<bool> AccessCodeExistsAsync(string accessCode, CancellationToken ct = default);

    Task CreateAsync(Test test, CancellationToken ct = default);

    /// <summary>
    /// Сохраняет изменения теста.
    /// </summary>
    Task UpdateAsync(Test test, CancellationToken ct = default);

    /// <summary>
    /// Удаляет тест и все связанные данные.
    /// </summary>
    Task DeleteAsync(Test test, CancellationToken ct = default);
}
