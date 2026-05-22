using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Students.DTOs;

namespace Orientir.Application.Students.Queries;

// ── Request ──────────────────────────────────────────────────────────────────

/// <summary>
/// Запрос полного профиля учащегося по идентификатору.
/// </summary>
/// <param name="Id">Идентификатор пользователя-учащегося.</param>
/// <param name="PsychologistUserId">Текущий психолог (заметка и избранное).</param>
public record GetStudentByIdQuery(int Id, int PsychologistUserId) : IRequest<StudentDto>;

// ── Handler ──────────────────────────────────────────────────────────────────

internal sealed class GetStudentByIdQueryHandler(
    IStudentRepository studentRepository,
    IPsychologistStudentBookmarkRepository bookmarks)
    : IRequestHandler<GetStudentByIdQuery, StudentDto>
{
    public async Task<StudentDto> Handle(GetStudentByIdQuery request, CancellationToken ct)
    {
        var user = await studentRepository.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException("Учащийся", request.Id);

        var bookmark = await bookmarks.GetAsync(request.PsychologistUserId, request.Id, ct);

        return user.ToDto(bookmark);
    }
}
