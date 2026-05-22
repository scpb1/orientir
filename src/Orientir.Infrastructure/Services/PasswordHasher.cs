using Orientir.Application.Interfaces;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Реализация хэширования паролей через BCrypt (BCrypt.Net-Next 4).
/// WorkFactor=12 — баланс безопасности и производительности для школьной системы.
/// </summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    /// <inheritdoc/>
    public string Hash(string plainPassword) =>
        BCrypt.Net.BCrypt.HashPassword(plainPassword, WorkFactor);

    /// <inheritdoc/>
    public bool Verify(string plainPassword, string hash) =>
        BCrypt.Net.BCrypt.Verify(plainPassword, hash);
}
