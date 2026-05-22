using Orientir.Domain.Entities;

namespace Orientir.Application.Interfaces;

/// <summary>
/// Репозиторий для общих операций с пользователями (психологи и учащиеся).
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Находит пользователя по логину.
    /// Возвращает <c>null</c>, если пользователь не найден.
    /// </summary>
    Task<User?> GetByLoginAsync(string login, CancellationToken ct = default);

    /// <summary>
    /// Находит пользователя по Id.
    /// Возвращает <c>null</c>, если пользователь не найден.
    /// </summary>
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// Создаёт нового пользователя. После сохранения <see cref="User.Id"/> заполняется БД.
    /// </summary>
    Task<User> CreateAsync(User user, CancellationToken ct = default);

    /// <summary>Сохраняет изменения существующего пользователя.</summary>
    Task UpdateAsync(User user, CancellationToken ct = default);

    /// <summary>Есть ли в системе хотя бы один пользователь с ролью психолога.</summary>
    Task<bool> AnyPsychologistExistsAsync(CancellationToken ct = default);
}
