using MediatR;
using Orientir.Application.Common;
using Orientir.Application.Interfaces;
using Orientir.Application.Students.DTOs;

namespace Orientir.Application.Students.Queries;

// ── Request ──────────────────────────────────────────────────────────────────

/// <summary>
/// Запрос списка учащихся с фильтрацией и сортировкой.
/// </summary>
/// <param name="PsychologistUserId">Текущий психолог (закладки и фильтр избранного).</param>
/// <param name="Filter">Параметры фильтрации и сортировки.</param>
public record GetStudentsQuery(int PsychologistUserId, StudentListFilter Filter)
    : IRequest<PagedResult<StudentListItemDto>>;

// ── Handler ──────────────────────────────────────────────────────────────────

internal sealed class GetStudentsQueryHandler(
    IStudentRepository studentRepository,
    IPsychologistStudentBookmarkRepository bookmarks)
    : IRequestHandler<GetStudentsQuery, PagedResult<StudentListItemDto>>
{
    public async Task<PagedResult<StudentListItemDto>> Handle(
        GetStudentsQuery request, CancellationToken ct)
    {
        var (users, totalCount) = await studentRepository.GetListAsync(
            request.Filter,
            request.PsychologistUserId,
            ct);

        var ids = users.Select(u => u.Id).ToArray();
        var map = await bookmarks.GetForStudentsAsync(request.PsychologistUserId, ids, ct);

        var items = users
            .Select(u => u.ToListItemDto(map.GetValueOrDefault(u.Id)))
            .ToList();

        return new PagedResult<StudentListItemDto>(items, totalCount);
    }
}
