using Orientir.Application.Interfaces;

namespace Orientir.Infrastructure.Services;

/// <summary>
/// Генерирует уникальные коды доступа к тестам по правилам системного анализа.
/// </summary>
internal sealed class TestAccessCodeGenerator(ITestRepository testRepository) : ITestAccessCodeGenerator
{
    private const string AllowedChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private const int CodeLength = 6;

    public async Task<string> GenerateUniqueAsync(CancellationToken ct = default)
    {
        while (true)
        {
            var candidate = new string(
                Enumerable.Range(0, CodeLength)
                    .Select(_ => AllowedChars[Random.Shared.Next(AllowedChars.Length)])
                    .ToArray());

            if (!await testRepository.AccessCodeExistsAsync(candidate, ct))
                return candidate;
        }
    }
}
