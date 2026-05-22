namespace Orientir.Infrastructure.Settings;

/// <summary>
/// Настройки JWT-токена, читаются из секции <c>Jwt</c> конфигурации.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    /// <summary>Секретный ключ подписи (минимум 32 символа).</summary>
    public string Key { get; init; } = string.Empty;

    /// <summary>Издатель токена.</summary>
    public string Issuer { get; init; } = string.Empty;

    /// <summary>Получатель токена.</summary>
    public string Audience { get; init; } = string.Empty;

    /// <summary>Время жизни токена в минутах.</summary>
    public int ExpiresInMinutes { get; init; } = 480;
}
