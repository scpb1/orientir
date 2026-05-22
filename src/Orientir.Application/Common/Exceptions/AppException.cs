namespace Orientir.Application.Common.Exceptions;

/// <summary>
/// Базовое исключение приложения. Соответствует HTTP 400 Bad Request.
/// Используется для нарушений бизнес-правил и ошибок валидации,
/// которые не обрабатываются FluentValidation.
/// </summary>
public class AppException(string message) : Exception(message);
