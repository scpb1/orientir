namespace Orientir.Application.Interfaces;

/// <summary>
/// Абстракция над алгоритмом хэширования паролей (BCrypt).
/// Вынесена в интерфейс, чтобы Application-слой не зависел от конкретной библиотеки.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Создаёт BCrypt-хэш из открытого текста пароля.</summary>
    string Hash(string password);

    /// <summary>Проверяет соответствие открытого пароля сохранённому хэшу.</summary>
    bool Verify(string password, string hash);
}
