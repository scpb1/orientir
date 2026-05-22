namespace Orientir.Application.Interfaces;

/// <summary>
/// Генерирует Excel-шаблоны для импорта учащихся.
/// </summary>
public interface IStudentTemplateService
{
    /// <summary>
    /// Создаёт Excel-шаблон с заголовками и примером строки для пакетного импорта учащихся.
    /// </summary>
    byte[] GenerateTemplate();
}
