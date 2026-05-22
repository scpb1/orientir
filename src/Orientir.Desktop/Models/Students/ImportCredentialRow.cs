namespace Orientir.Desktop.Models.Students;

/// <summary>Строка таблицы логинов и паролей после успешного импорта.</summary>
public sealed record ImportCredentialRow(string FullName, string Login, string Password);
