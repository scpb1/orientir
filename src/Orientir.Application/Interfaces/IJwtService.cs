using Orientir.Domain.Entities;

namespace Orientir.Application.Interfaces;

/// <summary>
/// Сервис для генерации JWT-токенов.
/// </summary>
public interface IJwtService
{
    /// <summary>
    /// Генерирует подписанный JWT-токен для указанного пользователя.
    /// Токен содержит claims: <c>sub</c> (Id пользователя), <c>name</c> (ФИО) и <c>role</c>.
    /// </summary>
    string GenerateToken(User user);
}
