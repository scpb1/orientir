namespace Orientir.Desktop.Models.Common;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount);
