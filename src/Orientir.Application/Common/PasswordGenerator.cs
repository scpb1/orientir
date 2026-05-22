namespace Orientir.Application.Common;

/// <summary>
/// Генератор временных паролей по правилам системного анализа:
/// 8 символов из набора [A-Za-z0-9].
/// </summary>
public static class PasswordGenerator
{
    private const string Chars =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    /// <summary>
    /// Генерирует случайный пароль длиной 8 символов.
    /// Используется <see cref="Random.Shared"/> — потокобезопасен в .NET 6+.
    /// </summary>
    public static string Generate() =>
        new(Enumerable.Range(0, 8)
            .Select(_ => Chars[Random.Shared.Next(Chars.Length)])
            .ToArray());
}
