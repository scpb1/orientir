using System.Text.RegularExpressions;

namespace Orientir.Application.Common;

/// <summary>
/// Генератор логина пользователя по правилам системного анализа:
/// <c>login = lowercase(фамилия без пробелов/дефисов) + userId</c>.
/// </summary>
public static partial class LoginGenerator
{
    // Регулярное выражение для удаления пробелов и дефисов из фамилии
    [GeneratedRegex(@"[\s\-]")]
    private static partial Regex SpacesAndDashes();

    /// <summary>
    /// Формирует логин на основе ФИО и присвоенного Id пользователя.
    /// </summary>
    /// <param name="fullName">ФИО в формате «Фамилия Имя Отчество».</param>
    /// <param name="userId">Id пользователя (должен быть уже сохранён в БД).</param>
    /// <returns>Логин вида <c>иванов1</c>, <c>козлова-смирнова23</c> → <c>козловасмирнова23</c>.</returns>
    public static string Generate(string fullName, int userId)
    {
        // Берём первое слово как фамилию
        var surname = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                              .FirstOrDefault()
                      ?? fullName;

        var normalized = SpacesAndDashes().Replace(surname.ToLower(), string.Empty);
        return normalized + userId;
    }
}
