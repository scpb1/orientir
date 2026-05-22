using Orientir.Domain.Enums;

namespace Orientir.Desktop.Services;

/// <summary>Контекст текущего пользователя для локальных вызовов бизнес-логики (аналог claims из JWT).</summary>
public interface ICurrentUserContext
{
    int? UserId { get; }
    UserRole? Role { get; }
    void SetFromToken(string? token);
    void Clear();
    int RequireUserId();
    void RequireRole(UserRole role);
}
