namespace Orientir.Application.Common.Exceptions;

/// <summary>
/// Ресурс не найден. Соответствует HTTP 404 Not Found.
/// </summary>
public class NotFoundException(string resourceName, object key)
    : Exception($"{resourceName} с идентификатором '{key}' не найден.");
