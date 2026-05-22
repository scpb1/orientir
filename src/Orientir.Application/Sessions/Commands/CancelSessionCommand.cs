using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;

namespace Orientir.Application.Sessions.Commands;

/// <summary>
/// Команда отмены незавершённой сессии текущим учащимся.
/// </summary>
public record CancelSessionCommand(int SessionId, int StudentId) : IRequest<Unit>;

internal sealed class CancelSessionCommandHandler(ITestSessionRepository sessionRepository)
    : IRequestHandler<CancelSessionCommand, Unit>
{
    public async Task<Unit> Handle(CancelSessionCommand request, CancellationToken ct)
    {
        var session = await sessionRepository.GetSessionByIdAsync(request.SessionId, request.StudentId, ct)
            ?? throw new NotFoundException("Сессия", request.SessionId);

        if (session.FinishedAt is not null)
            throw new AppException("Нельзя отменить уже завершённую сессию.");

        await sessionRepository.DeleteAsync(session, ct);
        return Unit.Value;
    }
}
