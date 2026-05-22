namespace Orientir.Application.Interfaces;

/// <summary>
/// Генератор уникальных кодов доступа к тестам.
/// </summary>
public interface ITestAccessCodeGenerator
{
    /// <summary>
    /// Генерирует уникальный 6-символьный код вида [A-Z0-9].
    /// </summary>
    Task<string> GenerateUniqueAsync(CancellationToken ct = default);
}
