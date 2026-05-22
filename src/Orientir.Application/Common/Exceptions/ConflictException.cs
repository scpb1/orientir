namespace Orientir.Application.Common.Exceptions;

/// <summary>Бизнес-конфликт (например, повторная первичная установка).</summary>
public sealed class ConflictException(string message) : Exception(message);
