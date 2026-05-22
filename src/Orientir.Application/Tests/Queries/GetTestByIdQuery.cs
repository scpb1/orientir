using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Tests.DTOs;

namespace Orientir.Application.Tests.Queries;

/// <summary>
/// Запрос деталей конкретного теста психолога.
/// </summary>
public record GetTestByIdQuery(int Id, int OwnerId) : IRequest<TestDetailsDto>;

internal sealed class GetTestByIdQueryHandler(ITestRepository testRepository)
    : IRequestHandler<GetTestByIdQuery, TestDetailsDto>
{
    public async Task<TestDetailsDto> Handle(GetTestByIdQuery request, CancellationToken ct)
    {
        var test = await testRepository.GetByIdAsync(request.Id, request.OwnerId, ct)
            ?? throw new NotFoundException("Тест", request.Id);

        return test.ToDetailsDto();
    }
}
