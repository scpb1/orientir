using System.Globalization;
using System.Text.RegularExpressions;

namespace Orientir.Application.Common;

/// <summary>Правила для необязательных логина и пароля из Excel при импорте учащихся.</summary>
public static partial class StudentImportCredentials
{
    public const int MinLoginLength = 2;
    public const int MaxLoginLength = 64;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 72;

    [GeneratedRegex(@"^[\p{L}0-9._\-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex LoginPattern();

    /// <summary>Приводит логин к нижнему регистру (как у автогенерации) для единообразия входа.</summary>
    public static string NormalizeLogin(string login) => login.Trim().ToLowerInvariant();

    /// <summary>Возвращает сообщение об ошибке или null, если значение допустимо.</summary>
    public static string? ValidateRequestedLogin(string login)
    {
        var trimmed = login.Trim();
        if (trimmed.Length < MinLoginLength || trimmed.Length > MaxLoginLength)
            return $"Логин: длина от {MinLoginLength} до {MaxLoginLength} символов.";

        if (!LoginPattern().IsMatch(trimmed))
            return "Логин: допустимы буквы, цифры, точка, подчёркивание и дефис, без пробелов.";

        return null;
    }

    public static string? ValidateRequestedPassword(string password)
    {
        if (password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
            return $"Пароль: длина от {MinPasswordLength} до {MaxPasswordLength} символов.";

        return null;
    }
}
