using MediatR;
using Orientir.Application.Interfaces;
using Orientir.Application.Tests.DTOs;

namespace Orientir.Application.Tests.Queries;

/// <summary>
/// Запрос списка тестов психолога.
/// </summary>
public record GetTestsQuery(int OwnerId, string? Search) : IRequest<IReadOnlyList<TestListItemDto>>;

internal sealed class GetTestsQueryHandler(ITestRepository testRepository)
    : IRequestHandler<GetTestsQuery, IReadOnlyList<TestListItemDto>>
{
    public async Task<IReadOnlyList<TestListItemDto>> Handle(GetTestsQuery request, CancellationToken ct)
    {
        var tests = await testRepository.GetListByOwnerAsync(request.OwnerId, request.Search, ct);
        return tests.Select(test => test.ToListItemDto()).ToArray();
    }
}
