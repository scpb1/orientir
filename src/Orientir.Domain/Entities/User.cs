using Orientir.Domain.Enums;

namespace Orientir.Domain.Entities;

public class User
{
    public int Id { get; set; }

    /// <summary>Полное ФИО пользователя.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Логин: lowercase(фамилия без пробелов/дефисов) + Id.
    /// Генерируется после первого сохранения (когда известен Id).
    /// </summary>
    public string Login { get; set; } = string.Empty;

    /// <summary>BCrypt-хэш пароля.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Пароль в открытом виде для выдачи ученику (кабинет психолога).
    /// Заполняется при создании, импорте и смене пароля; не используется для проверки входа.
    /// </summary>
    public string? PsychologistVisiblePassword { get; set; }

    public UserRole Role { get; set; }

    // ── Навигационные свойства ──────────────────────────────────────────
    public Student? Student { get; set; }

    /// <summary>Тесты, созданные этим психологом.</summary>
    public ICollection<Test> OwnedTests { get; set; } = [];

    /// <summary>Сессии тестирования (для учащегося).</summary>
    public ICollection<TestSession> TestSessions { get; set; } = [];
}
