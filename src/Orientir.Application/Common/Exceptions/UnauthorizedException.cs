namespace Orientir.Application.Common.Exceptions;

/// <summary>
/// Ошибка аутентификации. Соответствует HTTP 401 Unauthorized.
/// Сообщение передаётся напрямую в ответ клиенту,
/// поэтому формулируй его с учётом требований системного анализа.
/// </summary>
public class UnauthorizedException(string message) : Exception(message);
