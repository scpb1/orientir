using MediatR;
using Orientir.Application.Common;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.DTOs;

namespace Orientir.Application.Results.Queries;

/// <summary>
/// Запрос списка результатов текущего психолога с фильтрами и сортировкой.
/// </summary>
public record GetResultsQuery(int OwnerId, ResultListFilter Filter) : IRequest<PagedResult<ResultListItemDto>>;

internal sealed class GetResultsQueryHandler(ITestSessionRepository sessionRepository)
    : IRequestHandler<GetResultsQuery, PagedResult<ResultListItemDto>>
{
    public async Task<PagedResult<ResultListItemDto>> Handle(GetResultsQuery request, CancellationToken ct)
    {
        var (sessions, totalCount) = await sessionRepository.GetResultsAsync(request.OwnerId, request.Filter, ct);

        var items = sessions
            .Select(session =>
            {
                var student = session.Student.Student!;
                return new ResultListItemDto(
                    session.Id,
                    session.TestId,
                    session.Test.Name,
                    session.StudentId,
                    session.Student.FullName,
                    $"{student.CurrentClass}{student.ClassLetter}",
                    student.CurrentAge,
                    student.Gender,
                    session.FinishedAt!.Value,
                    session.IsChecked);
            })
            .ToArray();

        return new PagedResult<ResultListItemDto>(items, totalCount);
    }
}
