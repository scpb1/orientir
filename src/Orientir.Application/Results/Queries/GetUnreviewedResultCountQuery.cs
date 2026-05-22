using MediatR;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.DTOs;

namespace Orientir.Application.Results.Queries;

/// <summary>
/// Запрос количества непроверенных результатов текущего психолога.
/// </summary>
public record GetUnreviewedResultCountQuery(int OwnerId) : IRequest<UnreviewedResultCountDto>;

internal sealed class GetUnreviewedResultCountQueryHandler(ITestSessionRepository sessionRepository)
    : IRequestHandler<GetUnreviewedResultCountQuery, UnreviewedResultCountDto>
{
    public async Task<UnreviewedResultCountDto> Handle(GetUnreviewedResultCountQuery request, CancellationToken ct)
    {
        var count = await sessionRepository.CountUnreviewedResultsAsync(request.OwnerId, ct);
        return new UnreviewedResultCountDto(count);
    }
}
