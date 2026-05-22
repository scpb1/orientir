using Microsoft.EntityFrameworkCore;
using Orientir.Application.Interfaces;
using Orientir.Domain.Entities;
using Orientir.Infrastructure.Data;

namespace Orientir.Infrastructure.Repositories;

/// <summary>
/// Репозиторий тестов психолога на EF Core.
/// </summary>
internal sealed class TestRepository(AppDbContext db) : ITestRepository
{
    public async Task<IReadOnlyList<Test>> GetListByOwnerAsync(
        int ownerId,
        string? search = null,
        CancellationToken ct = default)
    {
        var query = db.Tests
            .AsNoTracking()
            .Include(test => test.Questions)
            .Where(test => test.OwnerId == ownerId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLower();
            query = query.Where(test => test.Name.ToLower().Contains(normalizedSearch));
        }

        return await query
            .OrderBy(test => test.Name)
            .ToListAsync(ct);
    }

    public Task<Test?> GetByIdAsync(int id, int ownerId, CancellationToken ct = default) =>
        db.Tests
            .Include(test => test.Questions)
            .FirstOrDefaultAsync(test => test.Id == id && test.OwnerId == ownerId, ct);

    public async Task<IReadOnlyList<Question>> GetQuestionsAsync(
        int testId,
        int ownerId,
        CancellationToken ct = default)
    {
        return await db.Questions
            .AsNoTracking()
            .Include(question => question.QuestionScales)
                .ThenInclude(link => link.Scale)
            .Where(question => question.TestId == testId && question.Test.OwnerId == ownerId)
            .OrderBy(question => question.Number)
            .ToListAsync(ct);
    }

    public Task<bool> NameExistsAsync(
        string name,
        int? excludingTestId = null,
        CancellationToken ct = default)
    {
        var normalizedName = name.Trim();

        return db.Tests.AnyAsync(
            test => test.Name == normalizedName &&
                    (!excludingTestId.HasValue || test.Id != excludingTestId.Value),
            ct);
    }

    public Task<bool> AccessCodeExistsAsync(string accessCode, CancellationToken ct = default)
    {
        var normalizedCode = accessCode.Trim().ToUpperInvariant();
        return db.Tests.AnyAsync(test => test.AccessCode == normalizedCode, ct);
    }

    public async Task CreateAsync(Test test, CancellationToken ct = default)
    {
        await NormalizeImportedScalesAsync(test, ct);
        db.Tests.Add(test);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Test test, CancellationToken ct = default)
    {
        db.Tests.Update(test);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Test test, CancellationToken ct = default)
    {
        db.Tests.Remove(test);
        await db.SaveChangesAsync(ct);
    }

    private async Task NormalizeImportedScalesAsync(Test test, CancellationToken ct)
    {
        var importedScalesByCode = test.Questions
            .SelectMany(question => question.QuestionScales.Select(link => link.Scale)
                .Concat(question.AnswerOptions.Select(option => option.Scale)))
            .GroupBy(scale => scale.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key.ToUpperInvariant(), group => group.First(), StringComparer.OrdinalIgnoreCase);

        if (importedScalesByCode.Count == 0)
            return;

        var codes = importedScalesByCode.Keys.ToArray();
        var persistedScales = await db.Scales
            .Where(scale => codes.Contains(scale.Code))
            .ToDictionaryAsync(scale => scale.Code.ToUpperInvariant(), StringComparer.OrdinalIgnoreCase, ct);

        foreach (var importedScale in importedScalesByCode.Values)
        {
            var normalizedCode = importedScale.Code.ToUpperInvariant();
            if (persistedScales.TryGetValue(normalizedCode, out _))
            {
                // Глобальный справочник: код шкалы уникален. Название в Excel — подсказка автора;
                // если шкала уже есть в БД, используем сохранённую запись независимо от текста в файле.
                continue;
            }


            var newScale = new Scale
            {
                Code = normalizedCode,
                Name = importedScale.Name,
                IsSystem = importedScale.IsSystem
            };

            db.Scales.Add(newScale);
            persistedScales.Add(normalizedCode, newScale);
        }

        foreach (var question in test.Questions)
        {
            foreach (var link in question.QuestionScales)
                link.Scale = persistedScales[link.Scale.Code.ToUpperInvariant()];

            foreach (var answerOption in question.AnswerOptions)
                answerOption.Scale = persistedScales[answerOption.Scale.Code.ToUpperInvariant()];
        }
    }
}
