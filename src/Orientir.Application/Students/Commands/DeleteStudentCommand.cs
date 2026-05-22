using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;

namespace Orientir.Application.Students.Commands;

// ── Request ──────────────────────────────────────────────────────────────────

/// <summary>
/// Команда удаления одного учащегося.
/// Удаляет пользователя и все связанные данные (каскадно).
/// </summary>
/// <param name="Id">Идентификатор пользователя-учащегося.</param>
public record DeleteStudentCommand(int Id) : IRequest<Unit>;

// ── Handler ──────────────────────────────────────────────────────────────────

internal sealed class DeleteStudentCommandHandler(IStudentRepository studentRepository)
    : IRequestHandler<DeleteStudentCommand, Unit>
{
    public async Task<Unit> Handle(DeleteStudentCommand request, CancellationToken ct)
    {
        // Проверяем существование перед удалением, чтобы вернуть 404 при отсутствии
        var user = await studentRepository.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException("Учащийся", request.Id);

        await studentRepository.DeleteAsync(user.Id, ct);

        return Unit.Value;
    }
}
