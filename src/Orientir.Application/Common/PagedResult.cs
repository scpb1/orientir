namespace Orientir.Application.Common;

/// <summary>
/// Обёртка для постраничного (или фильтрованного) результата запроса.
/// </summary>
/// <typeparam name="T">Тип элемента коллекции.</typeparam>
/// <param name="Items">Элементы текущей «страницы» (или всей выборки).</param>
/// <param name="TotalCount">Общее количество записей, соответствующих фильтру (без ограничений страницы).</param>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount);
