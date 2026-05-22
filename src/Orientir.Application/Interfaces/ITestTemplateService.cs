namespace Orientir.Application.Interfaces;

/// <summary>
/// Генерирует Excel-шаблоны для импорта тестов.
/// </summary>
public interface ITestTemplateService
{
    /// <summary>
    /// Создаёт минимальный Excel-шаблон с обязательными листами и заголовками.
    /// </summary>
    byte[] GenerateTemplate();
}
