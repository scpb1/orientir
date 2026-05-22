using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.DTOs;
using Orientir.Application.Results.Services;

namespace Orientir.Application.Results.Queries;

/// <summary>
/// Запрос детального результата завершённой сессии психолога-владельца теста.
/// </summary>
public record GetResultByIdQuery(int SessionId, int OwnerId) : IRequest<ResultDetailsDto>;

internal sealed class GetResultByIdQueryHandler(
    ITestSessionRepository sessionRepository,
    IResultDetailsBuilder resultDetailsBuilder)
    : IRequestHandler<GetResultByIdQuery, ResultDetailsDto>
{
    public async Task<ResultDetailsDto> Handle(GetResultByIdQuery request, CancellationToken ct)
    {
        var session = await sessionRepository.GetResultByIdAsync(request.SessionId, request.OwnerId, ct)
            ?? throw new NotFoundException("Результат", request.SessionId);

        return resultDetailsBuilder.Build(session);
    }
}
