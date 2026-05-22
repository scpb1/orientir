using Orientir.Domain.Entities;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Собирает полный каталог шкал, доступных во время импорта теста.
/// </summary>
internal sealed class TestImportScaleCatalogBuilder
{
    public IReadOnlyList<Scale> Build(IReadOnlyCollection<ParsedScale> parsedScales)
    {
        var scales = new List<Scale>
        {
            new() { Id = 1, Code = Scale.CodeOsn, Name = "Основная", IsSystem = true },
            new() { Id = 2, Code = Scale.CodeTimeB, Name = "Слишком быстро", IsSystem = true },
            new() { Id = 3, Code = Scale.CodeTimeD, Name = "Слишком долго", IsSystem = true },
            new() { Id = 4, Code = Scale.CodeRisk, Name = "Суммарный риск", IsSystem = true }
        };

        var nextId = scales.Max(scale => scale.Id) + 1;
        foreach (var parsedScale in parsedScales.OrderBy(scale => scale.Code, StringComparer.OrdinalIgnoreCase))
        {
            scales.Add(new Scale
            {
                Id = nextId++,
                Code = parsedScale.Code,
                Name = parsedScale.Name,
                IsSystem = false
            });
        }

        return scales;
    }
}
