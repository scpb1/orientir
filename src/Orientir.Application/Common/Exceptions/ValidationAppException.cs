using FluentValidation.Results;

namespace Orientir.Application.Common.Exceptions;

/// <summary>
/// Выбрасывается pipeline-поведением валидации при нарушении бизнес-правил.
/// Содержит словарь ошибок: поле → список сообщений.
/// </summary>
public class ValidationAppException : AppException
{
    /// <summary>Ошибки валидации, сгруппированные по имени поля.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationAppException(IEnumerable<ValidationFailure> failures)
        : base("Запрос содержит одну или несколько ошибок валидации.")
    {
        Errors = failures
            .GroupBy(f => f.PropertyName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).ToArray());
    }
}
